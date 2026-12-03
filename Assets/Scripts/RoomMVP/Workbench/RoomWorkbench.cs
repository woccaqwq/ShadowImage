using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class RoomWorkbench : MonoBehaviour
{
    public Camera workbenchCamera;
    public Camera shadowCompareCamera;
    public RenderTexture comparison;
    public Transform[] stagingAnchors;
    public PuzzlePlacementRules rules;
    public WorkbenchPuzzle[] puzzles;
    public Material whiteMaterial;
    public Material outlineMaterial;
    public Material warmMaterial;
    public LayerMask workbenchLayer;
    public int shadowLayer;

    sealed class PieceView
    {
        public MemoryItemConfig Item;
        public PuzzlePiece Piece;
        public Transform Anchor;
        public Renderer[] Body;
        public Renderer[] Outline;
        public Renderer[] Casters;
    }

    struct Pose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public PuzzleSlot Slot;
        public bool Inside;
    }

    readonly List<PieceView> active = new List<PieceView>();
    Renderer projectionSurface;
    WorkbenchPuzzle puzzle;
    PieceView held, moving;
    Pose previous, from, destination;
    Vector3 dragOffset;
    readonly Queue<Quaternion> turns = new Queue<Quaternion>();
    Quaternion turnStart, turnTarget;
    float turnElapsed;
    bool placeAfterTurn;
    const float TurnDuration = .18f;
    public string RotationFeedback { get; private set; }
    float feedbackUntil;
    float elapsed;
    float revealTime = -1;
    const float MoveDuration = .19f;
    public const float RevealDuration = 1.2f;
    public const float DefaultViewSize = 2.37f;

    public ProjectionGroupConfig Group => puzzle?.group;
    public bool Animating => moving != null;
    public bool Revealing => revealTime >= 0;
    public float Reveal => Mathf.Clamp01(revealTime / RevealDuration);
    public bool Solved => puzzle != null && puzzle.slots.All(slot => slot.Occupant);
    public string[] SolutionItems => active.Where(view => view.Piece.CurrentSlot).Select(view => view.Item.id).ToArray();
    public IEnumerable<string> DisplayedItems => active.Select(view => view.Item.id);
    public PuzzlePiece Piece(string id) => active.Single(view => view.Item.id == id).Piece;

    public void Open(ProjectionGroupConfig config, IEnumerable<MemoryItemConfig> available)
    {
        Close();
        puzzle = puzzles.Single(entry => entry.group == config);
        rules.slots = puzzle.slots;
        projectionSurface = rules.operationPlane.GetComponentsInChildren<MeshRenderer>()
            .Single(renderer => renderer.gameObject.layer == shadowLayer);

        rules.puzzleLight.transform.rotation = Quaternion.Euler(config.lightEuler);
        rules.puzzleLight.color = config.lightColor;
        rules.puzzleLight.intensity = config.lightIntensity;
        int index = 0;
        foreach (var item in available)
        {
            var piece = item.Spawn(transform);
            int layer = workbenchCamera.gameObject.layer;
            RoomVisuals.SetLayer(piece.transform, layer);
            var body = RoomVisuals.ColorGeometry(piece.transform, whiteMaterial);
            var view = new PieceView
            {
                Item = item,
                Piece = piece,
                Anchor = stagingAnchors[index++],
                Body = body,
                Outline = RoomVisuals.Outline(piece.transform, outlineMaterial),
                Casters = body.Select(ShadowCaster).ToArray()
            };
            SetOutlineStrength(view, 1);
            RoomVisuals.SetEnabled(view.Outline, false);
            active.Add(view);
            ApplyPose(view, StagingPose(view));
        }

        workbenchCamera.enabled = true;
        shadowCompareCamera.enabled = true;
        rules.puzzleLight.enabled = true;
        Physics.SyncTransforms();
    }

    Renderer ShadowCaster(Renderer source)
    {
        var caster = new GameObject("投影代理", typeof(MeshFilter), typeof(MeshRenderer));
        caster.layer = shadowLayer;
        caster.transform.SetParent(source.transform, false);
        caster.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
        var renderer = caster.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = projectionSurface.sharedMaterial;
        Vector3 normal = shadowCompareCamera.transform.forward;
        var properties = new MaterialPropertyBlock();
        properties.SetFloat("_Mask", 1);
        properties.SetVector("_Plane", new Vector4(normal.x, normal.y, normal.z, Vector3.Dot(normal, projectionSurface.transform.position)));
        properties.SetVector("_Direction", rules.puzzleLight.transform.forward);
        renderer.SetPropertyBlock(properties);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    static Pose StagingPose(PieceView view) => new Pose
    {
        Position = view.Anchor.position,
        Rotation = view.Anchor.rotation
    };

    static void ApplyPose(PieceView view, Pose pose)
    {
        view.Piece.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
        SetShadow(view, pose.Inside);
        if (pose.Slot && pose.Slot.Reserve(view.Piece)) pose.Slot.Commit(view.Piece);
    }

    static void SetShadow(PieceView view, bool inside)
    {
        foreach (var body in view.Body)
            body.shadowCastingMode = inside ? ShadowCastingMode.On : ShadowCastingMode.Off;
        RoomVisuals.SetEnabled(view.Casters, inside);
    }

    public bool CastsComparisonShadow(string id) =>
        active.Single(view => view.Item.id == id).Casters.Any(renderer => renderer.enabled);

    public void Close()
    {
        if (moving != null && destination.Slot) destination.Slot.Release(moving.Piece);
        foreach (var view in active)
        {
            view.Piece.CurrentSlot?.Release(view.Piece);
            view.Piece.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(view.Piece.gameObject);
            else DestroyImmediate(view.Piece.gameObject);
        }
        RotationFeedback = null;
        active.Clear();
        held = moving = null;
        turns.Clear();
        placeAfterTurn = false;
        puzzle = null;
        revealTime = -1;
        workbenchCamera.enabled = false;
        shadowCompareCamera.enabled = false;
        rules.puzzleLight.enabled = false;
    }

    public void ResetAll() => Close();

    public void ResetGroup()
    {
        if (puzzle == null || Revealing) return;
        if (moving != null && destination.Slot) destination.Slot.Release(moving.Piece);
        held = moving = null;
        turns.Clear();
        placeAfterTurn = false;
        RotationFeedback = null;
        foreach (var view in active)
        {
            view.Piece.CurrentSlot?.Release(view.Piece);
            ApplyPose(view, StagingPose(view));
            SetOutlineStrength(view, 1);
            RoomVisuals.SetEnabled(view.Outline, false);
        }
        Physics.SyncTransforms();
    }

    PieceView UnderCursor(Ray ray)
    {
        if (!Physics.Raycast(ray, out var hit, 30, workbenchLayer, QueryTriggerInteraction.Ignore)) return null;
        var piece = hit.collider.GetComponentInParent<PuzzlePiece>();
        return active.Find(view => view.Piece == piece);
    }

    public void TickInput(bool overUi)
    {
        if (Revealing) return;
        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetGroup();
            return;
        }
        HandlePointer(Input.mousePosition, overUi, Input.GetMouseButtonDown(0), Input.GetKeyDown(KeyCode.Q),
            Input.GetKeyDown(KeyCode.E), Input.mouseScrollDelta.y);
    }

    public void HandlePointer(Vector2 pointer, bool overUi, bool pressed, bool rotateLeft, bool rotateRight, float scroll)
    {
        if (puzzle == null || Animating || Revealing || placeAfterTurn) return;
        workbenchCamera.orthographicSize = Mathf.Max(DefaultViewSize, 3.65f / workbenchCamera.aspect);
        var ray = workbenchCamera.ScreenPointToRay(pointer);
        if (Time.unscaledTime >= feedbackUntil) RotationFeedback = null;
        bool click = pressed && !overUi;
        var hover = held ?? (overUi ? null : UnderCursor(ray));
        foreach (var view in active) RoomVisuals.SetEnabled(view.Outline, view == hover);
        if (!rules.PlanePoint(ray, 30, out var cursor)) return;

        if (held == null)
        {
            if (click && hover != null) BeginGrab(hover.Item.id, cursor);
            return;
        }

        float step = Group.rotationStep;
        float yaw = (rotateRight ? step : 0) - (rotateLeft ? step : 0);
        float pitch = scroll == 0 ? 0 : Mathf.Sign(scroll) * step;
        if (yaw != 0 || pitch != 0)
        {
            if (turns.Count == 0)
            {
                turnStart = turnTarget = held.Piece.transform.rotation;
                turnElapsed = 0;
            }
            turnTarget = Quaternion.AngleAxis(pitch, rules.operationPlane.right) *
                Quaternion.AngleAxis(yaw, rules.operationPlane.up) * turnTarget;
            turns.Enqueue(turnTarget);
            RotationFeedback = yaw != 0 ? $"水平旋转 {yaw:+0;-0}°" : $"上下旋转 {pitch:+0;-0}°";
            feedbackUntil = Time.unscaledTime + .65f;
        }
        MoveHeld(cursor + dragOffset, held.Piece.transform.rotation);
        if (click) PlaceHeld();
    }

    public bool BeginGrab(string id, Vector3? cursorOnPlane = null)
    {
        if (held != null || Animating || Revealing) return false;
        held = active.Find(view => view.Item.id == id);
        if (held == null) return false;
        previous = new Pose { Position = held.Piece.transform.position, Rotation = held.Piece.transform.rotation,
            Slot = held.Piece.CurrentSlot, Inside = held.Casters.Any(renderer => renderer.enabled) };
        dragOffset = cursorOnPlane.HasValue ? held.Piece.transform.position - cursorOnPlane.Value : Vector3.zero;
        held.Piece.CurrentSlot?.Release(held.Piece);
        RoomVisuals.SetEnabled(held.Outline, true);
        return true;
    }

    public void MoveHeld(Vector3 position, Quaternion rotation)
    {
        if (held == null) return;
        held.Piece.transform.SetPositionAndRotation(position, rotation);
        var result = rules.Evaluate(held.Piece, position, rotation, out _);
        SetShadow(held, result != PuzzlePlacementRules.Placement.Outside);
        SetOutlineStrength(held, result == PuzzlePlacementRules.Placement.Snap ? 1.6f : 1f);
    }

    MaterialPropertyBlock outlineProperties;
    void SetOutlineStrength(PieceView view, float strength)
    {
        var properties = outlineProperties ??= new MaterialPropertyBlock();
        properties.SetColor("_Color", new Color(1f, .72f, .26f) * strength);
        foreach (var renderer in view.Outline) renderer.SetPropertyBlock(properties);
    }

    public PuzzlePlacementRules.Placement PlaceHeld()
    {
        if (held == null) return PuzzlePlacementRules.Placement.Outside;
        var piece = held.Piece;
        if (turns.Count > 0)
        {
            placeAfterTurn = true;
            return rules.Evaluate(piece, piece.transform.position, turnTarget, out _);
        }
        SetOutlineStrength(held, 1);
        from = new Pose { Position = piece.transform.position, Rotation = piece.transform.rotation };
        var result = rules.Evaluate(piece, from.Position, from.Rotation, out var slot);
        if (result == PuzzlePlacementRules.Placement.Free)
        {
            SetShadow(held, true);
            held = null;
            Physics.SyncTransforms();
            return result;
        }

        destination = previous;
        if (slot)
        {
            destination = new Pose
            {
                Slot = slot,
                Position = slot.transform.position,
                Rotation = slot.SnapRotation(from.Rotation),
                Inside = true
            };
        }
        if (destination.Slot && !destination.Slot.Reserve(piece)) destination = StagingPose(held);
        moving = held;
        held = null;
        elapsed = 0;
        return result;
    }

    public void Advance(float delta)
    {
        if (Revealing)
        {
            revealTime += delta;
            return;
        }
        if (held != null && turns.Count > 0)
        {
            turnElapsed += delta;
            while (turnElapsed >= TurnDuration && turns.Count > 0)
            {
                turnStart = turns.Dequeue();
                turnElapsed -= TurnDuration;
            }
            var rotation = turns.Count == 0 ? turnStart : Quaternion.Slerp(turnStart, turns.Peek(),
                Mathf.SmoothStep(0, 1, turnElapsed / TurnDuration));
            MoveHeld(held.Piece.transform.position, rotation);
            if (turns.Count == 0 && placeAfterTurn)
            {
                placeAfterTurn = false;
                PlaceHeld();
            }
            return;
        }
        if (moving == null) return;
        elapsed += delta;
        float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / MoveDuration));
        var piece = moving.Piece;
        piece.transform.SetPositionAndRotation(Vector3.Lerp(from.Position, destination.Position, t),
            Quaternion.Slerp(from.Rotation, destination.Rotation, t));
        SetShadow(moving, rules.WithinPlacementArea(piece, piece.transform.position, piece.transform.rotation));
        if (t < 1) return;
        ApplyPose(moving, destination);

        moving = null;
        Physics.SyncTransforms();
        if (!Solved) return;
        revealTime = 0;
        foreach (var view in active.Where(view => view.Piece.CurrentSlot))
        {
            foreach (var renderer in view.Body) renderer.sharedMaterial = warmMaterial;
            SetOutlineStrength(view, .8f);
            RoomVisuals.SetEnabled(view.Outline, true);
        }
    }
}
