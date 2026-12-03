using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public partial class WhiteboxRoomBuilder
{
    void BuildArchitecture(Transform world)
    {
        var structure = At("建筑与网格", world, Vector3.zero);
        var floorMaterial = Lit("Floor", new Color(.33f, .35f, .39f));
        var grid = new Texture2D(128, 128, TextureFormat.RGB24, true)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4
        };
        var pixels = new Color32[128 * 128];
        for (int y = 0; y < 128; y++)
        for (int x = 0; x < 128; x++)
        {
            byte tone = (byte)(x < 2 || y < 2 ? 179 : 123);
            pixels[y * 128 + x] = new Color32(tone, tone, tone, 255);
        }
        grid.SetPixels32(pixels);
        grid.Apply();
        floorMaterial.mainTexture = Save(grid, "Floor grid");
        floorMaterial.mainTextureScale = Vector2.one * 8;
        var floor = Shape(PrimitiveType.Plane, "8 × 8 米网格地面", structure, Vector3.zero,
            new Vector3(.8f, 1, .8f), floorMaterial, false);
        var floorCollider = floor.gameObject.AddComponent<BoxCollider>();
        floorCollider.size = new Vector3(10, .2f, 10);
        floorCollider.center = Vector3.down * .1f;
        Box("天花板", structure, new Vector3(0, 3.6f, 0), new Vector3(8.3f, .2f, 8.3f), wall);
        for (int side = -1; side <= 1; side += 2)
        {
            Box("侧墙", structure, new Vector3(4.1f * side, 1.75f, 0), new Vector3(.2f, 3.5f, 8.2f), wall);
            Box("端墙", structure, new Vector3(0, 1.75f, 4.1f * side), new Vector3(8, 3.5f, .2f), wall);
            Box("横梁", structure, new Vector3(0, 3.34f, 2.6f * side), new Vector3(8, .27f, .20f), edge);
            Box("纵梁", structure, new Vector3(2.2f * side, 3.34f, 0), new Vector3(.22f, .27f, 8), edge);
            Box("侧踢脚", structure, new Vector3(3.97f * side, .08f, 0), new Vector3(.06f, .16f, 8), edge);
            Box("端踢脚", structure, new Vector3(0, .08f, 3.97f * side), new Vector3(8, .16f, .06f), edge);
            Box("后墙立柱", structure, new Vector3(3.79f * side, 1.75f, 3.79f), new Vector3(.30f, 3.5f, .30f), edge);
        }
        Box("中央横梁", structure, new Vector3(0, 3.33f, .1f), new Vector3(8, .28f, .24f), edge);
    }

    void BuildFurniture(Transform world)
    {
        var desk = At("书桌", world, new Vector3(.84f, 0, .63f));
        Box("桌面", desk, new Vector3(0, .87f, 0), new Vector3(2.40f, .16f, 1.24f), furniture);
        Box("前围板", desk, new Vector3(0, .62f, -.46f), new Vector3(2.18f, .26f, .08f), edge);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Box("桌脚", desk, new Vector3(1.07f * x, .40f, .49f * z), new Vector3(.15f, .80f, .15f), furniture);

        var shelf = At("左侧书架", world, new Vector3(-3.63f, 0, .38f));
        Box("背板", shelf, new Vector3(-.25f, 1.4f, 0), new Vector3(.09f, 2.8f, 2.52f), edge);
        for (int i = 0; i < 5; i++)
            Box("层板", shelf, new Vector3(.035f, .12f + .66f * i, 0), new Vector3(.63f, .12f, 2.58f), furniture);
        for (int side = -1; side <= 1; side += 2)
            Box("侧板", shelf, new Vector3(.034f, 1.4f, 1.25f * side), new Vector3(.66f, 2.8f, .12f), furniture);
        for (int i = 0; i < 5; i++)
            Box("书脊", shelf, new Vector3(.06f, 1.60f + i * .013f, .18f + i * .097f),
                new Vector3(.36f, .20f + i * .026f, .075f), i % 2 == 0 ? edge : paper);

        var cabinet = At("矮柜", world, new Vector3(1.48f, 0, 3.26f));
        Box("柜体", cabinet, new Vector3(0, .42f, 0), new Vector3(2.90f, .73f, .92f), furniture);
        Box("柜面", cabinet, new Vector3(0, .83f, -.01f), new Vector3(3.00f, .12f, 1f), furniture);
        for (int i = -1; i <= 1; i++)
        {
            Box("柜门", cabinet, new Vector3(i * .94f, .48f, -.48f), new Vector3(.89f, .57f, .055f), wall);
            Box("把手", cabinet, new Vector3(i * .94f, .6f, -.53f), new Vector3(.28f, .045f, .05f), metal);
        }

        var rear = At("后桌", world, new Vector3(-1.77f, 0, 3.30f));
        Box("桌面", rear, new Vector3(0, .79f, 0), new Vector3(2.03f, .12f, .94f), furniture);
        for (int side = -1; side <= 1; side += 2)
            Box("桌腿", rear, new Vector3(.88f * side, .365f, 0), new Vector3(.15f, .73f, .79f), edge);
        Box("后墙搁板", world, new Vector3(-1.47f, 1.85f, 3.69f), new Vector3(1.96f, .10f, .52f), furniture);
        Box("后墙凹板", world, new Vector3(.20f, 2.50f, 3.96f), new Vector3(4.51f, 1.40f, .06f), edge);
        Box("后墙暖灰板", world, new Vector3(.20f, 2.50f, 3.92f), new Vector3(4.40f, 1.30f, .04f), wall);
    }

    Light BuildRoomLights(Transform world)
    {
        var lamp = At("L0_Light_01", world, new Vector3(1.69f, .95f, .83f));
        Shape(PrimitiveType.Cylinder, "台灯底座", lamp, new Vector3(0, .025f, 0), new Vector3(.35f, .025f, .35f), metal);
        Shape(PrimitiveType.Cylinder, "灯杆", lamp, new Vector3(.055f, .30f, .027f), new Vector3(.054f, .29f, .054f), metal);
        var shade = At("斜向灯罩", lamp, new Vector3(-.028f, .60f, .015f));
        shade.localRotation = Quaternion.Euler(0, -18, -32);
        Shape(PrimitiveType.Cylinder, "灯罩", shade, Vector3.zero, new Vector3(.27f, .134f, .27f), furniture);
        Shape(PrimitiveType.Cylinder, "灯口", shade, new Vector3(0, -.137f, 0), new Vector3(.243f, .009f, .243f), warm, false);
        Point("桌面照明", lamp, new Vector3(-.12f, .40f, -.025f), 1.55f, 2.5f,
            new Color(1, .86f, .68f), LightShadows.Soft);

        var pendant = At("L0_Light_02", world, new Vector3(1.42f, 2.83f, 2.55f));
        Shape(PrimitiveType.Cylinder, "吊线", pendant, new Vector3(0, .39f, 0), new Vector3(.035f, .30f, .035f), metal);
        Shape(PrimitiveType.Cylinder, "吊灯罩", pendant, new Vector3(0, .11f, 0), new Vector3(.74f, .11f, .74f), furniture);
        Shape(PrimitiveType.Cylinder, "发光面", pendant, Vector3.zero, new Vector3(.64f, .014f, .64f), warm, false);
        Point("吊灯照明", pendant, new Vector3(0, -.18f, 0), 1.9f, 5.8f,
            new Color(.93f, .94f, 1));
        return Point("柔和环境补光", world, new Vector3(-1.25f, 2.7f, -1.55f), 1.02f, 7.6f,
            new Color(.77f, .84f, 1));
    }

    RoomLightInteractable BuildLightSwitch(Transform world, RoomLightConfig config)
    {
        var root = At(config.id + "_Switch", world, new Vector3(3.16f, 1.35f, 3.95f));
        Box("开关面板", root, Vector3.zero, new Vector3(.15f, .22f, .07f), metal, false);
        var rocker = Box("翘板", root, new Vector3(0, 0, -.046f), new Vector3(.08f, .115f, .03f), paper, false);
        rocker.localRotation = Quaternion.Euler(-12, 0, 0);
        var view = root.gameObject.AddComponent<RoomLightInteractable>();
        view.bubbleOffset = new Vector3(0, .18f, -.07f);
        view.outlines = RoomVisuals.Outline(root, blueOutline);
        var trigger = root.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = Vector3.back * .025f;
        trigger.size = new Vector3(.18f, .25f, .12f);
        view.interactionCollider = trigger;

        var instance = UsePrefab(view, "Interactables/LightSwitch");
        var pendant = world.Find(config.id);
        var lamp = pendant.Find("吊灯照明").GetComponent<Light>();
        var emitter = pendant.Find("发光面").GetComponent<Renderer>();
        lamp.enabled = emitter.enabled = config.initiallyOn;
        PrefabUtility.RecordPrefabInstancePropertyModifications(lamp);
        PrefabUtility.RecordPrefabInstancePropertyModifications(emitter);
        instance.lightConfig = config;
        instance.controlledLights = new[] { lamp };
        instance.emissiveRenderers = new[] { emitter };
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
        return instance;
    }

    WhiteboxAnchor BuildAnchor(Transform world, ProjectionGroupConfig group, Vector3 position, bool clock)
    {
        var root = At(group.id, world, position);
        var anchor = root.gameObject.AddComponent<WhiteboxAnchor>();
        anchor.group = group;
        anchor.bubbleOffset = Vector3.up * .90f;
        var trigger = root.gameObject.AddComponent<BoxCollider>();
        trigger.center = new Vector3(0, .36f, 0);
        trigger.size = new Vector3(.72f, .72f, .56f);
        trigger.isTrigger = true;
        anchor.interactionCollider = trigger;

        var wire = At("呼吸虚线", root, Vector3.zero);
        anchor.dashed = wire;
        var corners = new List<Vector3>();
        foreach (float z in new[] { -.236f, .212f })
            corners.AddRange(new[]
            {
                new Vector3(-.33f, .015f, z), new Vector3(.33f, .015f, z),
                new Vector3(.33f, .72f, z), new Vector3(-.33f, .72f, z)
            });
        Path(wire, corners[0], corners[1], corners[2], corners[3], corners[0]);
        Path(wire, corners[4], corners[5], corners[6], corners[7], corners[4]);
        for (int i = 0; i < 4; i++) Path(wire, corners[i], corners[i + 4]);
        if (clock)
        {
            Path(wire, Enumerable.Range(0, 65).Select(i =>
            {
                float angle = i * Mathf.PI / 32;
                return new Vector3(Mathf.Cos(angle) * .235f, .34f + Mathf.Sin(angle) * .235f, -.24f);
            }).ToArray());
            Path(wire, new Vector3(0, .50f, -.24f), new Vector3(0, .34f, -.24f), new Vector3(.14f, .31f, -.24f));
        }

        var icon = At("锁定图标", root, new Vector3(0, .34f, -.246f));
        Box("锁身", icon, Vector3.zero, new Vector3(.17f, .14f, .024f), white, false);
        Box("锁孔", icon, new Vector3(0, 0, -.016f), new Vector3(.035f, .049f, .015f), metal, false);
        Box("锁梁左", icon, new Vector3(-.053f, .103f, 0), new Vector3(.023f, .075f, .022f), white, false);
        Box("锁梁右", icon, new Vector3(.053f, .103f, 0), new Vector3(.023f, .075f, .022f), white, false);
        Box("锁梁顶", icon, new Vector3(0, .14f, 0), new Vector3(.116f, .022f, .022f), white, false);
        anchor.lockIcon = icon.gameObject;
        icon.gameObject.SetActive(!clock);

        var model = At(clock ? "具现 · 摆钟" : "具现 · 八音盒", root, Vector3.zero);
        if (clock) Clock(model);
        else MusicBox(model);
        model.gameObject.SetActive(false);
        anchor.manifestation = model;
        anchor.manifestationLight = Point("具现暖光", root, new Vector3(0, .54f, -.31f), .65f, 1.55f,
            new Color(1, .77f, .43f));
        anchor.manifestationLight.enabled = false;
        return anchor;
    }

    void Path(Transform parent, params Vector3[] points)
    {
        var line = At("虚线段", parent, Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.startWidth = line.endWidth = .012f;
        line.numCapVertices = 2;
        line.textureMode = LineTextureMode.Tile;
        line.sharedMaterial = dashed;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    void Clock(Transform root)
    {
        Box("摆钟底座", root, new Vector3(0, .04f, 0), new Vector3(.61f, .08f, .33f), warm);
        CylinderFront("钟身", root, new Vector3(0, .35f, -.005f), .55f, .16f, warm);
        CylinderFront("钟面", root, new Vector3(0, .35f, -.096f), .478f, .024f, dial);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6;
            var mark = Box("刻度", root, new Vector3(.208f * Mathf.Sin(angle), .35f + .208f * Mathf.Cos(angle), -.114f),
                new Vector3(.011f, i % 3 == 0 ? .034f : .019f, .010f), metal, false);
            mark.localRotation = Quaternion.Euler(0, 0, -i * 30);
        }
        Box("分针", root, new Vector3(.080f, .35f, -.122f), new Vector3(.16f, .015f, .012f), metal, false);
        var hour = Box("时针", root, new Vector3(.056f, .333f, -.127f), new Vector3(.113f, .018f, .012f), metal, false);
        hour.localRotation = Quaternion.Euler(0, 0, -10);
        for (int side = -1; side <= 1; side += 2)
            Shape(PrimitiveType.Sphere, "钟铃", root, new Vector3(side * .20f, .61f, 0), Vector3.one * .145f, warm);
    }

    void MusicBox(Transform root)
    {
        Box("八音盒底", root, new Vector3(0, .105f, 0), new Vector3(.66f, .21f, .44f), warm);
        Box("内衬", root, new Vector3(0, .218f, 0), new Vector3(.58f, .027f, .37f), dial);
        var lid = Box("打开的盒盖", root, new Vector3(0, .415f, .231f), new Vector3(.66f, .47f, .060f), warm);
        lid.localRotation = Quaternion.Euler(17, 0, 0);
        for (int i = -1; i <= 1; i += 2)
        {
            var roll = Shape(PrimitiveType.Cylinder, "白色滚轴", root, new Vector3(0, .256f, i * .080f),
                new Vector3(.074f, .223f, .074f), white);
            roll.localRotation = Quaternion.Euler(0, 0, 90);
        }
        Box("盒扣", root, new Vector3(0, .13f, -.225f), new Vector3(.10f, .065f, .022f), dial);
    }

    void CylinderFront(string name, Transform parent, Vector3 position, float diameter, float depth, Material material)
    {
        var part = Shape(PrimitiveType.Cylinder, name, parent, position, new Vector3(diameter, depth * .5f, diameter), material);
        part.localRotation = Quaternion.Euler(90, 0, 0);
    }
}
