using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public partial class WhiteboxRoomBuilder
{
    RoomWorkbench BuildWorkbench(PatientRoomConfig config)
    {
        var stage = Root("WorkbenchStage");
        stage.position = Vector3.down * 100;
        stage.gameObject.layer = WorkLayer;
        var workbench = stage.gameObject.AddComponent<RoomWorkbench>();
        workbench.workbenchLayer = 1 << WorkLayer;
        workbench.shadowLayer = ShadowLayer;
        workbench.whiteMaterial = white;
        workbench.warmMaterial = warm;
        workbench.outlineMaterial = yellowOutline;

        var rules = stage.gameObject.AddComponent<PuzzlePlacementRules>();
        rules.operationPlane = At("OperationPlane", stage, new Vector3(.80f, .24f, 0));
        rules.placementAreaSize = new Vector3(3.52f, 2.19f, 1.20f);
        rules.frameHalfSize = new Vector2(1.76f, 1.095f);
        rules.positionTolerance = .20f;
        rules.angleTolerance = 14;
        workbench.rules = rules;
        var frame = rules.operationPlane;
        for (int side = -1; side <= 1; side += 2)
        {
            Box("立体画框横边", frame, new Vector3(0, side * 1.178f, 0),
                new Vector3(3.85f, .166f, .36f), white, false).gameObject.layer = WorkLayer;
            Box("立体画框竖边", frame, new Vector3(side * 1.843f, 0, 0),
                new Vector3(.166f, 2.19f, .36f), white, false).gameObject.layer = WorkLayer;
        }

        workbench.workbenchCamera = CameraAt("WorkbenchCamera", stage, Vector3.zero, 1 << WorkLayer);
        var view = workbench.workbenchCamera;
        view.transform.localRotation = Quaternion.Euler(5, -8, 0);
        view.transform.localPosition = new Vector3(-.67f, -.12f, 0) - view.transform.forward * 8;
        view.gameObject.layer = WorkLayer;
        view.orthographic = true;
        view.orthographicSize = RoomWorkbench.DefaultViewSize;
        view.clearFlags = CameraClearFlags.Depth;
        view.depth = 2;
        view.enabled = false;
        Directional("工作台柔光", stage, new Vector3(27, -31, 0), .94f, 1 << WorkLayer, false);

        var receiver = Shape(PrimitiveType.Quad, "投影接收幕", frame, new Vector3(0, 0, ReceiverDepth),
            new Vector3(CompareSize * CompareAspect * 2, CompareSize * 2, 1),
            MaterialAsset("Projection receiver", "RoomMVP/Projection Receiver", Color.white), false);
        receiver.gameObject.layer = ShadowLayer;
        receiver.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        rules.puzzleLight = Directional("PuzzleLight", stage, Vector3.zero, 1, 1 << ShadowLayer, true);
        rules.puzzleLight.enabled = false;

        workbench.comparison = Save(new RenderTexture(640, 400, 24, RenderTextureFormat.ARGB32), "Live projection");
        workbench.shadowCompareCamera = CameraAt("ShadowCompareCamera", frame, new Vector3(0, 0, -4), 1 << ShadowLayer);
        var compare = workbench.shadowCompareCamera;
        compare.gameObject.layer = ShadowLayer;
        compare.orthographic = true;
        compare.orthographicSize = CompareSize;
        compare.aspect = CompareAspect;
        compare.targetTexture = workbench.comparison;
        compare.enabled = false;

        var positions = new[]
        {
            new Vector3(-2.42f, .85f, 0), new Vector3(-2.42f, 1.70f, 0), new Vector3(-.63f, 1.86f, 0),
            new Vector3(.24f, 1.86f, 0), new Vector3(1.15f, 1.86f, 0), new Vector3(2.06f, 1.86f, 0)
        };
        workbench.stagingAnchors = positions.Select((position, index) =>
            At("StagingAnchor " + (index + 1), stage, position)).ToArray();

        var a = Slots(config.groups[0], frame, (config.items[0], new Vector2(-.57f, -.35f), Vector3.zero),
            (config.items[1], new Vector2(.52f, .22f), Vector3.zero));
        var b = Slots(config.groups[1], frame, (config.items[2], new Vector2(0, -.30f), Vector3.zero),
            (config.items[3], new Vector2(-.12f, .30f), new Vector3(0, 0, 90)),
            (config.items[4], new Vector2(-.30f, -.30f), new Vector3(0, 0, 180)),
            (config.items[5], new Vector2(.30f, -.30f), new Vector3(0, 0, 180)));
        workbench.puzzles = new[] { a, b };
        rules.slots = a.slots;
        return workbench;
    }

    WorkbenchPuzzle Slots(ProjectionGroupConfig group, Transform plane,
        params (MemoryItemConfig item, Vector2 position, Vector3 euler)[] solution)
    {
        var root = At("参考解 " + group.id, plane, Vector3.zero);
        var slots = solution.Select((entry, index) =>
        {
            var holder = At("槽位 " + (index + 1), root, entry.position);
            holder.localRotation = Quaternion.Euler(entry.euler);
            var slot = holder.gameObject.AddComponent<PuzzleSlot>();
            slot.allowedGroup = entry.item.group;
            return slot;
        }).ToArray();
        group.targetSilhouette = Save(WhiteboxRoomArtwork.Silhouette(solution, Quaternion.Euler(group.lightEuler) * Vector3.forward,
            ReceiverDepth, CompareSize * 2, CompareAspect), group.id + "_Silhouette");
        group.completedImage = Save(WhiteboxRoomArtwork.Completed(group.id == "L0_Shadow_A"), group.id + "_Completed");
        EditorUtility.SetDirty(group);
        return new WorkbenchPuzzle { group = group, slots = slots };
    }
}
