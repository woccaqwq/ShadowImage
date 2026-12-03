using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public partial class WhiteboxRoomBuilder
{
    public const string ScenePath = "Assets/Scenes/L0.unity";
    const string AssetPath = "Assets/RoomMVP";
    const int WorkLayer = 24, ShadowLayer = 25, PreviewLayer = 26;
    const float CompareSize = 1.21f, CompareAspect = 1.6f, ReceiverDepth = 1.43f;

    Material wall, edge, furniture, metal, paper, white, dial, warm, yellowOutline, blueOutline, dashed;
    readonly List<Renderer> clueOutlines = new List<Renderer>();

    [MenuItem("Tools/Whitebox Room/Build L0")]
    public static void Build()
    {
        if (!Application.isBatchMode)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
                !EditorUtility.DisplayDialog("Build L0", "重新生成会覆盖 L0 场景和对应的白模配置。",
                    "重新生成", "取消")) return;
        }
        new WhiteboxRoomBuilder().Generate();
    }

    void Generate()
    {
        SetLayers();
        if (!AssetDatabase.IsValidFolder(AssetPath)) AssetDatabase.CreateFolder("Assets", "RoomMVP");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.36f, .38f, .42f);
        wall = Lit("Wall", new Color(.235f, .254f, .285f));
        edge = Lit("Trim", new Color(.175f, .192f, .218f));
        furniture = Lit("Furniture", new Color(.315f, .328f, .348f));
        metal = Lit("Dark metal", new Color(.16f, .17f, .18f));
        paper = Lit("Paper", new Color(.56f, .60f, .64f));
        white = Lit("White geometry", new Color(.94f, .95f, .97f), new Color(.11f, .11f, .12f));
        dial = Lit("Clock dial", new Color(.68f, .71f, .75f));
        warm = Lit("Manifested white", new Color(.96f, .92f, .81f), new Color(.25f, .19f, .09f));
        yellowOutline = MaterialAsset("Gold outline", "RoomMVP/Outline", new Color(1, .76f, .29f));
        blueOutline = MaterialAsset("Blue outline", "RoomMVP/Outline", new Color(.27f, .81f, 1));
        dashed = MaterialAsset("Dashed anchor", "RoomMVP/Dashed", Color.white);

        var world = Root("L0_患者房间 · 林屿");
        BuildArchitecture(world);
        BuildFurniture(world);
        var config = BuildData();
        var flow = Root("房间流程").gameObject.AddComponent<RoomFlowController>();
        flow.config = config;
        flow.roomFill = BuildRoomLights(world);
        flow.spawn = At("探索出生点", world, new Vector3(.18f, .035f, -2.5f));
        var player = At("第一人称玩家", world, flow.spawn.position).gameObject.AddComponent<FirstPersonPlayer>();
        player.look = player.GetComponent<PlayerLook>();
        var camera = CameraAt("探索相机", player.transform, new Vector3(0, 1.65f, 0), 1);
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        player.view = camera;
        flow.player = player;
        flow.treatment = camera.gameObject.AddComponent<RoomCameraTreatment>();
        flow.treatment.filter = MaterialAsset("Room camera filter", "RoomMVP/Camera Treatment", Color.white);
        flow.interactor = player.gameObject.AddComponent<RoomInteractor>();
        flow.interactor.view = camera;
        flow.titleCamera = CameraAt("标题取景相机", world, new Vector3(-2.25f, 1.62f, -3.67f), 1);
        flow.titleCamera.transform.LookAt(new Vector3(-.72f, 1.48f, 1.25f));
        flow.titleCamera.fieldOfView = 59;
        flow.dialogueCamera = CameraAt("意识对话取景相机", world, new Vector3(-.43f, 1.66f, -2.18f), 1);
        flow.dialogueCamera.transform.LookAt(new Vector3(.60f, 1.20f, 1.37f));
        flow.dialogueCamera.enabled = false;
        camera.enabled = false;
        flow.collectibles = BuildCollectibles(world, config);
        flow.clues = BuildClues(world, config);
        flow.clueOutlines = clueOutlines.ToArray();
        flow.anchors = new[]
        {
            BuildAnchor(world, config.groups[0], new Vector3(.29f, .95f, .60f), true),
            BuildAnchor(world, config.groups[1], new Vector3(1.79f, .89f, 2.94f), false)
        };
        flow.workbench = BuildWorkbench(config);
        flow.ui = BuildCanvas();

        flow = Package(flow);
        flow.lights = new[] { BuildLightSwitch(world, config.lights[0]) };
        PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save " + ScenePath);
        Debug.Log("WHITEBOX_ROOM_BUILT " + ScenePath);
    }

    static void SetLayers()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = settings.FindProperty("layers");
        foreach (var layer in new[] { (WorkLayer, "Workbench"), (ShadowLayer, "WorkbenchShadow"), (PreviewLayer, "RoomItemPreview") })
        {
            var entry = layers.GetArrayElementAtIndex(layer.Item1);
            int existing = LayerMask.NameToLayer(layer.Item2);
            if ((!string.IsNullOrEmpty(entry.stringValue) && entry.stringValue != layer.Item2) ||
                (existing >= 0 && existing != layer.Item1))
                throw new InvalidOperationException("Layer slot unavailable: " + layer.Item2);
            entry.stringValue = layer.Item2;
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    RoomUI BuildCanvas()
    {
        var ui = Root("患者房间 · UGUI").gameObject.AddComponent<RoomUI>();
        var go = new GameObject("Room Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(ui.transform, false);
        ui.canvas = go.GetComponent<Canvas>();
        ui.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = .5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var preview = Root("离屏 · 物品预览");
        preview.position = new Vector3(0, -130, 0);
        ui.previews = preview.gameObject.AddComponent<RoomItemPreviews>();
        ui.previews.pivot = preview;
        ui.previews.whiteMaterial = white;
        var camera = CameraAt("PreviewCamera", preview, Vector3.back * 5, 1 << PreviewLayer);
        camera.gameObject.layer = PreviewLayer;
        camera.orthographic = true;
        camera.backgroundColor = Color.clear;
        camera.enabled = false;
        ui.previews.previewCamera = camera;
        Directional("预览柔光", preview, new Vector3(28, -34, 0), .96f, 1 << PreviewLayer, false);
        return ui;
    }

    static Transform Root(string name) => new GameObject(name).transform;

    static Transform At(string name, Transform parent, Vector3 position)
    {
        var result = Root(name);
        result.SetParent(parent, false);
        result.localPosition = position;
        return result;
    }

    static Camera CameraAt(string name, Transform parent, Vector3 position, int mask)
    {
        var camera = At(name, parent, position).gameObject.AddComponent<Camera>();
        camera.cullingMask = mask;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.04f, .044f, .052f);
        camera.nearClipPlane = .045f;
        camera.farClipPlane = 34;
        camera.renderingPath = RenderingPath.Forward;
        camera.allowHDR = false;
        return camera;
    }

    static Light Point(string name, Transform root, Vector3 position, float intensity, float range, Color color, LightShadows shadows = LightShadows.None)
    {
        var light = At(name, root, position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = intensity;
        light.range = range;
        light.color = color;
        light.shadows = shadows;
        light.cullingMask = 1;
        light.renderMode = LightRenderMode.ForcePixel;
        return light;
    }

    static Light Directional(string name, Transform root, Vector3 euler, float intensity, int mask, bool shadows)
    {
        var light = At(name, root, Vector3.zero).gameObject.AddComponent<Light>();
        light.transform.rotation = Quaternion.Euler(euler);
        light.type = LightType.Directional;
        light.cullingMask = mask;
        light.intensity = intensity;
        light.shadows = shadows ? LightShadows.Hard : LightShadows.None;
        light.shadowBias = .012f;
        light.shadowNormalBias = .035f;
        light.shadowCustomResolution = 2048;
        light.renderMode = LightRenderMode.ForcePixel;
        return light;
    }

    static Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collider = true) =>
        Shape(PrimitiveType.Cube, name, parent, position, size, material, collider);

    static Transform Shape(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size,
        Material material, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider && go.TryGetComponent<Collider>(out var collision)) UnityEngine.Object.DestroyImmediate(collision);
        return go.transform;
    }

    static Material Lit(string name, Color color, Color emission = default)
    {
        var material = new Material(Shader.Find("Standard"));
        material.color = color;
        material.SetFloat("_Glossiness", .18f);
        if (emission.maxColorComponent > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        return Save(material, name);
    }

    static Material MaterialAsset(string name, string shaderName, Color color)
    {
        var shader = Shader.Find(shaderName);
        if (!shader) throw new InvalidOperationException("Missing shader " + shaderName);
        var material = new Material(shader);
        if (material.HasProperty("_Color")) material.color = color;
        return Save(material, name);
    }

    static T Save<T>(T incoming, string name) where T : UnityEngine.Object
    {
        string extension = incoming is Material ? ".mat" : incoming is RenderTexture ? ".renderTexture" : ".asset";
        var path = Folder(ResourceFolder(extension, name)) + "/" + name + extension;
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        incoming.name = name;
        if (existing && !path.StartsWith(SampleData + "/", StringComparison.Ordinal))
        {
            UnityEngine.Object.DestroyImmediate(incoming);
            return existing;
        }
        if (!existing)
        {
            AssetDatabase.CreateAsset(incoming, path);
            return incoming;
        }
        if (existing is Texture2D texture && incoming is Texture2D source)
        {
            texture.Reinitialize(source.width, source.height, source.format, source.mipmapCount > 1);
            texture.SetPixels32(source.GetPixels32());
            texture.wrapMode = source.wrapMode;
            texture.filterMode = source.filterMode;
            texture.anisoLevel = source.anisoLevel;
            texture.Apply();
        }
        else EditorUtility.CopySerialized(incoming, existing);
        UnityEngine.Object.DestroyImmediate(incoming);
        EditorUtility.SetDirty(existing);
        return existing;
    }
}
