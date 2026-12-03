using System;
using System.IO;
using FilePath = System.IO.Path;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

public partial class WhiteboxRoomBuilder
{
    public const string TemplatePath = "Assets/Scenes/RoomMVP_Template.unity";
    const string SampleData = AssetPath + "/Levels/L0";
    const string TemplateData = AssetPath + "/Levels/Template";

    static string Folder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            int split = path.LastIndexOf('/');
            var parent = Folder(path.Substring(0, split));
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(split + 1))))
                throw new IOException("Cannot create " + path);
        }
        return path;
    }

    static string ResourceFolder(string extension, string name)
    {
        if (extension == ".mat") return AssetPath + "/Shared/Materials";
        if (extension == ".renderTexture") return AssetPath + "/Shared/Rendering";
        if (name == "Floor grid") return AssetPath + "/Shared/Textures";
        return SampleData;
    }

    // Capture a library asset once. Subsequent builds instantiate the author's current prefab.
    static T UsePrefab<T>(T source, string key) where T : Component
    {
        var path = AssetPath + "/Prefabs/" + key + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var t = source.transform;
        var parent = t.parent;
        var position = t.localPosition;
        var rotation = t.localRotation;
        var scale = t.localScale;
        var name = t.name;
        bool active = t.gameObject.activeSelf;
        if (!prefab)
        {
            Folder(path.Substring(0, path.LastIndexOf('/')));
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.gameObject.SetActive(true);
            prefab = PrefabUtility.SaveAsPrefabAsset(t.gameObject, path);
            if (!prefab) throw new IOException("Cannot save " + path);
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = name;
        instance.transform.localPosition = position;
        instance.transform.localRotation = rotation;
        instance.transform.localScale = scale;
        instance.SetActive(active);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        Object.DestroyImmediate(source.gameObject);
        return instance.GetComponent<T>();
    }

    static RoomFlowController Package(RoomFlowController source)
    {
        var world = source.spawn.parent;
        foreach (var pair in new[] {
            ("建筑与网格", "Systems/RoomShell"), ("书桌", "Furniture/Desk"), ("左侧书架", "Furniture/Bookshelf"),
            ("矮柜", "Furniture/Cabinet"), ("后桌", "Furniture/RearTable"), ("L0_Light_01", "Furniture/DeskLamp"),
            ("L0_Light_02", "Furniture/PendantLamp"), ("后墙搁板", "Furniture/WallShelf") })
            UsePrefab(world.Find(pair.Item1), pair.Item2);

        var config = source.config;
        var items = source.collectibles.Select(view => {
            var item = view.item;
            var bubbleOffset = view.bubbleOffset;
            view.item = null;
            var instance = UsePrefab(view, "Interactables/Memory" + item.prefab.name);
            instance.item = item;
            instance.bubbleOffset = bubbleOffset;
            var piece = instance.GetComponentInChildren<PuzzlePiece>(true);
            piece.name = item.title;
            piece.group = item.group;
            piece.transform.localScale = Vector3.one * item.scale;
            piece.RefreshGeometry();
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece);
            foreach (var transform in piece.GetComponentsInChildren<Transform>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            return instance;
        }).ToArray();
        var clues = source.clues.Select(view => {
            var data = view.clue;
            view.clue = null;
            var instance = UsePrefab(view, "Interactables/ClueNote");
            instance.clue = data;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            return instance;
        }).ToArray();
        var anchors = source.anchors.Select((anchor, index) => {
            var data = anchor.group;
            var model = index == 0 ? "Clock" : "MusicBox";
            anchor.manifestation = UsePrefab(anchor.manifestation, "Furniture/" + model);
            anchor.group = null;
            var instance = UsePrefab(anchor, "Interactables/Anchor" + model);
            instance.group = data;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            return instance;
        }).ToArray();

        var bench = source.workbench;
        var puzzles = bench.puzzles;
        foreach (var puzzle in puzzles)
        {
            var root = puzzle.slots[0].transform.parent;
            root.SetParent(null, true);
            for (int i = 0; i < puzzle.slots.Length; i++)
            {
                var slot = puzzle.slots[i];
                var allowed = slot.allowedGroup;
                slot.allowedGroup = null;
                slot = UsePrefab(slot, "Interactables/PuzzleSlot");
                slot.allowedGroup = allowed;
                PrefabUtility.RecordPrefabInstancePropertyModifications(slot);
                puzzle.slots[i] = slot;
            }
        }
        bench.puzzles = Array.Empty<WorkbenchPuzzle>();
        bench.rules.slots = Array.Empty<PuzzleSlot>();
        bench = UsePrefab(bench, "Systems/WorkbenchStage");
        foreach (var puzzle in puzzles)
            puzzle.slots[0].transform.parent.SetParent(bench.rules.operationPlane, true);
        bench.puzzles = puzzles;
        bench.rules.slots = puzzles[0].slots;
        PrefabUtility.RecordPrefabInstancePropertyModifications(bench.rules);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bench);

        var fill = source.roomFill;
        source.player = UsePrefab(source.player, "Systems/Player");
        source.player.transform.SetParent(source.transform, true);
        source.interactor = source.player.GetComponent<RoomInteractor>();
        source.treatment = source.player.view.GetComponent<RoomCameraTreatment>();
        source.spawn.SetParent(source.transform, true);
        source.titleCamera.transform.SetParent(source.transform, true);
        source.dialogueCamera.transform.SetParent(source.transform, true);
        source.ui.previews.transform.SetParent(source.ui.transform, true);
        Object.FindObjectOfType<EventSystem>().transform.SetParent(source.ui.transform, true);
        source.ui = UsePrefab(source.ui, "Systems/RoomUI");
        source.ui.transform.SetParent(source.transform, true);
        source.config = null;
        source.roomFill = null;
        source.workbench = null;
        source.collectibles = Array.Empty<CollectibleMemoryObject>();
        source.clues = Array.Empty<ClueInteractable>();
        source.anchors = Array.Empty<WhiteboxAnchor>();
        source.clueOutlines = Array.Empty<Renderer>();
        var flow = UsePrefab(source, "Systems/RoomSystems");
        flow.config = config;
        flow.roomFill = fill;
        flow.workbench = bench;
        flow.collectibles = items;
        flow.clues = clues;
        flow.anchors = anchors;
        flow.clueOutlines = clues.SelectMany(clue => clue.GetComponentsInChildren<MeshRenderer>(true))
            .Where(renderer => renderer.name == "轮廓").Cast<Renderer>().ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
        return flow;
    }

    // One-time conversion of the authored scene, including its existing transforms and data GUIDs.
    public static void MigrateSample()
    {
        foreach (var file in Directory.GetFiles(AssetPath).Select(path => path.Replace('\\','/')).ToArray())
        {
            var extension = FilePath.GetExtension(file);
            if (extension != ".mat" && extension != ".asset" && extension != ".renderTexture") continue;
            var folder = Folder(ResourceFolder(extension, FilePath.GetFileNameWithoutExtension(file)));
            var error = AssetDatabase.MoveAsset(file, folder + "/" + FilePath.GetFileName(file));
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var flow = Object.FindObjectOfType<RoomFlowController>();
        if (!PrefabUtility.IsPartOfPrefabInstance(flow))
            flow = Package(flow);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(TemplatePath)) BuildTemplate();
    }

    public static void BuildTemplate()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.36f, .38f, .42f);
        var world = Root("患者房间");
        InstantiateSystem("RoomShell").transform.SetParent(world, false);
        var flow = InstantiateSystem("RoomSystems").GetComponent<RoomFlowController>();
        var bench = InstantiateSystem("WorkbenchStage").GetComponent<RoomWorkbench>();
        bench.transform.position = Vector3.down * 100;
        flow.workbench = bench;
        flow.roomFill = Point("柔和环境补光", world, new Vector3(-1.25f, 2.7f, -1.55f), 1.02f, 7.6f,
            new Color(.77f, .84f, 1));
        flow.config = AssetDatabase.LoadAssetAtPath<PatientRoomConfig>(TemplateData + "/Patient Room.asset");
        if (!flow.config) flow.config = NewRoomConfig("Template", TemplateData);
        PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bench.transform);
        if (!EditorSceneManager.SaveScene(scene, TemplatePath)) throw new IOException(TemplatePath);
        AssetDatabase.SaveAssets();
    }

    static GameObject InstantiateSystem(string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPath + "/Prefabs/Systems/" + name + ".prefab");
        return (GameObject)PrefabUtility.InstantiatePrefab(asset);
    }

    static PatientRoomConfig NewRoomConfig(string id, string folder)
    {
        var room = ScriptableObject.CreateInstance<PatientRoomConfig>();
        room.id = id;
        room.patient = "新患者";
        room.items = Array.Empty<MemoryItemConfig>();
        room.groups = Array.Empty<ProjectionGroupConfig>();
        room.lights = Array.Empty<RoomLightConfig>();
        room.clues = Array.Empty<ClueConfig>();
        room.dialogue = new[] { "谢谢你。" };
        room.carryObjectives = Array.Empty<CarryableObjectiveConfig>();
        AssetDatabase.CreateAsset(room, Folder(folder) + "/Patient Room.asset");
        return room;
    }

    [MenuItem("Tools/Whitebox Room/Create new level...")]
    public static void CreateNewLevel()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var path = EditorUtility.SaveFilePanelInProject("创建白模关卡", "L1", "unity", "选择未使用的关卡名", "Assets/Scenes");
        if (string.IsNullOrEmpty(path)) return;
        CreateLevel(path);
    }

    internal static void CreateLevel(string path)
    {
        string id = FilePath.GetFileNameWithoutExtension(path);
        var data = AssetPath + "/Levels/" + id;
        if (File.Exists(path) || Directory.Exists(data)) throw new IOException("关卡或配置目录已存在：" + id);
        if (!AssetDatabase.CopyAsset(TemplatePath, path)) throw new IOException("Cannot copy " + TemplatePath);
        try
        {
            var scene = EditorSceneManager.OpenScene(path);
            var flow = Object.FindObjectOfType<RoomFlowController>();
            flow.config = NewRoomConfig(id, data);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
            AssetDatabase.SaveAssets();
        }
        catch
        {
            EditorSceneManager.OpenScene(TemplatePath);
            AssetDatabase.DeleteAsset(path);
            if (AssetDatabase.IsValidFolder(data)) AssetDatabase.DeleteAsset(data);
            throw;
        }
    }
}
