using System;
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-150)]
public sealed class RoomFlowController : MonoBehaviour
{
    public enum Mode { Title, Explore3D, InventoryUI, ClueReaderUI, PuzzleWorkbenchUI, ConsciousnessDialogueUI, Pause, Transition }

    public PatientRoomConfig config;
    public FirstPersonPlayer player;
    public RoomInteractor interactor;
    public RoomWorkbench workbench;
    public RoomUI ui;
    public Transform spawn;
    public Camera titleCamera;
    public Camera dialogueCamera;
    public RoomCameraTreatment treatment;
    public CollectibleMemoryObject[] collectibles;
    public ClueInteractable[] clues;
    public WhiteboxAnchor[] anchors;
    public RoomLightInteractable[] lights = Array.Empty<RoomLightInteractable>();
    public Renderer[] clueOutlines;
    public Light roomFill;

    public Mode State { get; private set; }
    public RoomInventoryPool Pool { get; private set; }
    public StageProgressionManager Stages { get; private set; }

    const float MemoryDuration = 4.8f;
    int dialogueLine;
    int exploreInputFrame = -1;
    float noticeUntil;
    float roomFillIntensity;
    Coroutine transition;
    RoomInteractable aimed;

    void Awake()
    {
        roomFillIntensity = roomFill.intensity;
        player.look.ExternalCursorControl = true;
        Pool = new RoomInventoryPool(config.items);
        Stages = new StageProgressionManager(config, Pool);
        ui.Initialize(this);
        ReturnToTitle();
    }

    public void StartTreatment()
    {
        if (State != Mode.Title) return;
        ResetRoom();
        Switch(Mode.Explore3D);
    }

    public void Resume()
    {
        if (State == Mode.Pause) Switch(Mode.Explore3D);
    }

    public void Pause()
    {
        if (State == Mode.Explore3D) Switch(Mode.Pause);
    }

    public void OpenInventory()
    {
        if (State != Mode.Explore3D) return;
        Switch(Mode.InventoryUI);
        ui.OpenInventory();
    }

    public void ClosePanel()
    {
        switch (State)
        {
            case Mode.PuzzleWorkbenchUI when !workbench.Revealing:
                workbench.Close();
                Switch(Mode.Explore3D);
                break;
            case Mode.InventoryUI:
            case Mode.ClueReaderUI:
                Switch(Mode.Explore3D);
                break;
        }
    }

    public void ReturnToTitle()
    {
        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
        }
        ResetRoom();
        Switch(Mode.Title);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ResetRoom()
    {
        workbench.ResetAll();
        Pool.Reset();
        Stages.Reset();
        aimed = null;
        noticeUntil = 0;
        ui.SetNotice(null, null);
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.ResetVerticalSpeed();
        player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        player.look.ResetPitch(player.view);
        body.enabled = true;
        RefreshRoom();
        Physics.SyncTransforms();
    }

    void Switch(Mode next)
    {
        exploreInputFrame = -1;
        State = next;
        bool exploring = next == Mode.Explore3D;
        player.ExternalInputBlocked = !exploring;
        if (exploring) player.look.Capture();
        titleCamera.enabled = next == Mode.Title;
        dialogueCamera.enabled = next == Mode.ConsciousnessDialogueUI || (next == Mode.Transition && Stages.Complete);
        player.view.enabled = !titleCamera.enabled && !dialogueCamera.enabled;
        RefreshMarkers();
        treatment.SetMode(next);
        ui.Show(next);
        if (exploring) ui.SetAim(null, default);
        if (next != Mode.Explore3D && next != Mode.Transition) ui.SetNotice(null, null);
    }

    void RefreshRoom()
    {
        foreach (var collectible in collectibles)
            collectible.gameObject.SetActive(Pool.State(collectible.item.id) == MemoryItemState.WorldCollectible);
        foreach (var anchor in anchors) anchor.Refresh(Stages);
        foreach (var light in lights ?? Array.Empty<RoomLightInteractable>()) light.Refresh(Stages);
        RefreshMarkers();
        roomFill.intensity = roomFillIntensity * (Stages.Complete ? 1.55f : 1f);
    }

    void RefreshMarkers()
    {
        bool visible = State != Mode.PuzzleWorkbenchUI && !Stages.Complete;
        foreach (var collectible in collectibles) RoomVisuals.SetEnabled(collectible.outlines, visible);
        foreach (var anchor in anchors) anchor.ShowMarker(visible);
        foreach (var light in lights ?? Array.Empty<RoomLightInteractable>()) light.ShowMarker(visible);
        RoomVisuals.SetEnabled(clueOutlines, visible);
    }

    public void Collect(MemoryItemConfig item)
    {
        if (State != Mode.Explore3D || !Pool.Collect(item.id)) return;
        RefreshRoom();
        Notice(item.title + " · 已收录", "可在背包物品页查阅", 2.5f);
    }

    public void Read(ClueConfig clue)
    {
        if (State != Mode.Explore3D) return;
        Pool.Record(clue);
        Switch(Mode.ClueReaderUI);
        ui.ShowClue(clue);
    }

    public bool OpenGroup(ProjectionGroupConfig group)
    {
        if (State != Mode.Explore3D) return false;
        switch (Stages.GetBlockReason(group))
        {
            case ProjectionBlockReason.Completed:
                return false;
            case ProjectionBlockReason.Prerequisites:
                Notice(group.lockedHint, null, 3);
                return false;
            case ProjectionBlockReason.LightRequired:
                Notice(group.unlitHint, null, 3);
                return false;
        }
        workbench.Open(group, Pool.Available);
        Switch(Mode.PuzzleWorkbenchUI);
        ui.ShowWorkbench(group, workbench.comparison);
        return true;
    }

    public void ToggleLight(RoomLightConfig light)
    {
        if (State != Mode.Explore3D || !light) return;
        bool turnOn = !Stages.IsLit(light.id);
        if (!turnOn && !light.canTurnOff) return;
        if (!Stages.SetLight(light, turnOn))
        {
            Notice(light.lockedHint, null, 3);
            return;
        }
        RefreshRoom();
        Notice(turnOn ? light.turnOnNotice : light.title + "已关闭", null, 3);
    }

    void Notice(string text, string sub, float duration)
    {
        noticeUntil = Time.unscaledTime + duration;
        ui.SetNotice(text, sub);
    }

    void Update()
    {
        if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil)
        {
            noticeUntil = 0;
            ui.SetNotice(null, null);
        }

        bool escape = Input.GetKeyDown(KeyCode.Escape);
        bool backpack = Input.GetKeyDown(KeyCode.B);
        bool interact = Input.GetKeyDown(KeyCode.F);
        switch (State)
        {
            case Mode.Explore3D:
                if (escape) Pause();
                else exploreInputFrame = Time.frameCount;
                break;
            case Mode.InventoryUI:
                if (backpack || escape) ClosePanel();
                break;
            case Mode.ClueReaderUI:
                if (interact || escape) ClosePanel();
                break;
            case Mode.PuzzleWorkbenchUI:
                if (escape && !workbench.Revealing)
                {
                    ClosePanel();
                    break;
                }
                workbench.TickInput(ui.BlocksWorkbenchPointer(Input.mousePosition));
                AdvanceWorkbench(Time.unscaledDeltaTime);
                break;
            case Mode.ConsciousnessDialogueUI:
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) AdvanceDialogue();
                break;
            case Mode.Pause:
                if (escape) Resume();
                break;
        }
    }

    void LateUpdate()
    {
        if (State != Mode.Explore3D || exploreInputFrame != Time.frameCount) return;
        ProcessExploreInput(Application.isFocused, player.AcceptInput, Cursor.lockState,
            Input.GetKeyDown(KeyCode.B), Input.GetKeyDown(KeyCode.F));
    }

    public void ProcessExploreInput(bool focused, bool acceptsInput, CursorLockMode cursor, bool backpack, bool interact)
    {
        if (State != Mode.Explore3D) return;
        if (!focused || !acceptsInput || cursor != CursorLockMode.Locked)
        {
            ui.SetAim(null, default);
            return;
        }
        if (backpack) { OpenInventory(); return; }
        aimed = interactor.FindTarget();
        ui.SetAim(aimed ? aimed.Prompt(this) : null,
            aimed ? player.view.WorldToViewportPoint(aimed.BubblePosition) : default);
        if (aimed && interact) aimed.Interact(this);
    }

    public void AdvanceWorkbench(float delta)
    {
        if (State != Mode.PuzzleWorkbenchUI) return;
        workbench.Advance(delta);
        ui.UpdateReveal(workbench.Revealing, workbench.Reveal, workbench.RotationFeedback);
        if (workbench.Reveal < 1) return;
        var group = workbench.Group;
        var items = workbench.SolutionItems;
        workbench.Close();
        if (!Stages.Manifest(group, items))
        {
            Switch(Mode.Explore3D);
            return;
        }
        RefreshRoom();
        Switch(Mode.Transition);
        Notice("“" + group.memory + "”", "记忆显现", MemoryDuration);
        transition = StartCoroutine(RevealManifestation(group));
    }

    IEnumerator RevealManifestation(ProjectionGroupConfig group)
    {
        var anchor = Array.Find(anchors, candidate => candidate.group == group);
        var model = anchor.manifestation;
        yield return ScaleManifestation(model);
        if (Stages.Complete)
        {
            while (Time.unscaledTime < noticeUntil) yield return null;
            dialogueLine = -1;
            Switch(Mode.ConsciousnessDialogueUI);
            AdvanceDialogue();
        }
        else Switch(Mode.Explore3D);
        transition = null;
    }

    static IEnumerator ScaleManifestation(Transform model)
    {
        float elapsed = 0;
        while (elapsed < .8f)
        {
            model.localScale = Vector3.one * Mathf.Lerp(.48f, 1, Mathf.SmoothStep(0, 1, elapsed / .8f));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        model.localScale = Vector3.one;
    }

    public void AdvanceDialogue()
    {
        if (State != Mode.ConsciousnessDialogueUI) return;
        dialogueLine++;
        if (dialogueLine < config.dialogue.Length)
        {
            ui.ShowDialogue(config.patient, config.dialogue[dialogueLine]);
            return;
        }
        Switch(Mode.Transition);
        Notice("治疗完成", config.patient + "的房间里，时间重新走动了。", 2.8f);
        transition = StartCoroutine(HealingEnd());
    }

    IEnumerator HealingEnd()
    {
        yield return new WaitForSecondsRealtime(2.8f);
        transition = null;
        ReturnToTitle();
    }
}
