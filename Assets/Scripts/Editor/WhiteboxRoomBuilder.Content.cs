using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public partial class WhiteboxRoomBuilder
{
    PatientRoomConfig BuildData()
    {
        var items = new[]
        {
            Item("L0_Item_01", "白色方体 · 01", "SmallCube", "Cube", .37f, true,
                "方正的积木边沿被反复摩挲。林屿记得，桌上的钟需要这样一块沉稳的底座。"),
            Item("L0_Item_02", "白色圆锥 · 02", "SmallCone", "Cone", .48f, true,
                "尖端像一根指针。转动它时，凝在三点一刻的那段时间仿佛也跟着松动。"),
            Item("L0_Item_03", "白色方体 · 03", "Sample/SampleCube", "Cube", 1.2f, false,
                "摆钟复原后，后墙搁板上显出一块方体。浅浅的划痕让林屿想起八音盒方正的底座。"),
            Item("L0_Item_04", "白色圆锥 · 04", "Sample/SampleCone", "Cone", 1.2f, false,
                "矮柜上显出一枚圆锥。林屿记得有一枚横放在方体上方，尖端向左。"),
            Item("L0_Item_05", "白色圆锥 · 05", "Sample/SampleCone", "Cone", 1.2f, false,
                "书架上层显出一枚圆锥。有两枚要倒过来，尖端向下，分别放在方体两侧。"),
            Item("L0_Item_06", "白色圆锥 · 06", "Sample/SampleCone", "Cone", 1.2f, false,
                "后桌上也显出一枚圆锥。三枚的大小一样，调换位置也能拼出同样的影子。")
        };
        var clues = new[]
        {
            Clue("L0_Clue_01", "书桌边的旧便签",
                "“桌上的摆钟停在三点一刻以后，我就再也没调过它。”\n\n“如果能把凌乱的积木重新摆回灯下，也许阴影会替我想起那天的声音。”",
                "书桌上缺失的摆钟，可用方体作底座，让圆锥的尖端朝上。"),
            Clue("L0_Clue_02", "书架夹缝的旧纸条",
                "“小时候我总把圆锥藏在书和书之间。摆钟一响，我就把三枚一样大的圆锥找出来，和方体摆在一起。”",
                "摆钟复原后，到后墙搁板、矮柜右侧、左侧书架上层和后桌寻找一块方体与三枚圆锥。"),
            Clue("L0_Clue_03", "矮柜旁的病历摘录",
                "诊疗记录：林屿可以复述钟停下的时刻，但很难接着谈起八音盒。\n\n他记得自己先打开矮柜右边墙上的吊灯，再把两枚圆锥倒放在方体两侧，第三枚横放在上面，尖端向左。",
                "修好摆钟、打开吊灯后，在矮柜处拼合一块方体和三枚可互换的圆锥。")
        };
        var pendant = ScriptableObject.CreateInstance<RoomLightConfig>();
        pendant.id = "L0_Light_02";
        pendant.title = "房间吊灯";
        pendant.turnOnNotice = "房间吊灯亮了，光落在矮柜上。";
        pendant = Save(pendant, pendant.id);
        var a = Group("L0_Shadow_A", "书桌的一角", "桌面空了一角，仿佛缺少某种规律的节拍……",
            "停摆的钟留下了一个方正的底座和一枚向上的尖尖指针。", "",
            Array.Empty<string>(), new[] { "L0_Item_03", "L0_Item_04", "L0_Item_05", "L0_Item_06" }, new Vector3(5, -7, 0),
            "三点一刻的滴答声停下后，我以为把一切都锁起来就不会痛了。");
        var b = Group("L0_Shadow_B", "矮柜里的旋律", "矮柜里留出了一格，像是在等一段熟悉的旋律……",
            "摆钟复原后出现的一块方体和三枚圆锥都用得上。三枚圆锥可以互换，两枚尖端朝下分放方体两侧，另一枚横放在上方，尖端朝左。", "先修复书桌上停在三点一刻的摆钟。",
            new[] { "L0_Shadow_A" }, Array.Empty<string>(), Vector3.zero,
            "原来我想念的并非那一刻，而是后来也还可以响起的旋律。",
            new[] { pendant.id }, "矮柜这边太暗了，试着先打开矮柜右边墙上的吊灯开关吧。");
        var config = ScriptableObject.CreateInstance<PatientRoomConfig>();
        config.id = "L0";
        config.patient = "林屿";
        config.items = items;
        config.clues = clues;
        config.groups = new[] { a, b };
        config.lights = new[] { pendant };
        config.carryObjectives = Array.Empty<CarryableObjectiveConfig>();
        config.dialogue = new[]
        {
            "谢谢你把这些凌乱的影子重新拼在一起……现在，我好像敢再听一次那段声音了。",
            "那天钟停在三点一刻。我把八音盒收了起来，怕一打开，又会回到那一天。",
            "刚才听见它时，我还是有些难过。可我也想起来，有人曾坐在这张桌前陪我听到曲终。",
            "我可以想念那个人，也可以继续往前走。两件事，好像可以同时做到。",
            "等我回去，我想给钟重新上一次发条。让三点一刻以后，也还有新的时间。",
            "今天就先听到这里吧。谢谢你陪我，把它们带回房间。"
        };
        return Save(config, config.id + "_PatientRoom");
    }

    static MemoryItemConfig Item(string id, string title, string group, string prefab, float scale, bool unlocked, string description)
    {
        var item = ScriptableObject.CreateInstance<MemoryItemConfig>();
        item.id = id;
        item.title = title;
        item.group = group == null ? null : AssetDatabase.LoadAssetAtPath<PieceGroup>("Assets/PuzzleGroups/" + group + ".asset");
        item.prefab = AssetDatabase.LoadAssetAtPath<PuzzlePiece>("Assets/Prefabs/PuzzlePieces/" + prefab + ".prefab");
        item.scale = scale;
        item.initiallyUnlocked = unlocked;
        item.description = description;
        if (!item.prefab || (group != null && !item.group)) throw new InvalidOperationException("Missing puzzle asset " + id);
        return Save(item, id);
    }

    static ClueConfig Clue(string id, string title, string body, string hint)
    {
        var clue = ScriptableObject.CreateInstance<ClueConfig>();
        clue.id = id;
        clue.title = title;
        clue.body = body;
        clue.relatedHint = hint;
        return Save(clue, id);
    }

    static ProjectionGroupConfig Group(string id, string title, string positive, string negative, string locked,
        string[] prerequisites, string[] unlocks, Vector3 light, string memory,
        string[] requiredLights = null, string unlitHint = null)
    {
        var group = ScriptableObject.CreateInstance<ProjectionGroupConfig>();
        group.id = id;
        group.title = title;
        group.positiveHint = positive;
        group.negativeHint = negative;
        group.lockedHint = locked;
        group.prerequisites = prerequisites;
        group.requiredLights = requiredLights;
        group.unlitHint = unlitHint;
        group.unlockItems = unlocks;
        group.lightEuler = light;
        group.memory = memory;
        return Save(group, id);
    }

    CollectibleMemoryObject[] BuildCollectibles(Transform world, PatientRoomConfig config)
    {
        var points = new[]
        {
            new Vector3(-3.48f, 1.735f, -.39f), new Vector3(-1.90f, 1.09f, 3.12f),
            new Vector3(-1.25f, 2.087f, 3.68f), new Vector3(2.25f, 1.13f, 2.96f),
            new Vector3(-3.48f, 2.40f, -.41f), new Vector3(-2.28f, 1.09f, 3.19f)
        };
        return config.items.Select((item, index) =>
        {
            var root = At(item.id, world, points[index]);
            var shape = item.Spawn(root);
            RoomVisuals.ColorGeometry(shape.transform, white);
            var collectible = root.gameObject.AddComponent<CollectibleMemoryObject>();
            collectible.item = item;
            collectible.outlines = RoomVisuals.Outline(shape.transform, yellowOutline);
            collectible.bubbleOffset = Vector3.up * .32f;
            root.gameObject.SetActive(item.initiallyUnlocked);
            return collectible;
        }).ToArray();
    }

    ClueInteractable[] BuildClues(Transform world, PatientRoomConfig config)
    {
        var positions = new[]
        {
            new Vector3(.96f, .974f, .22f), new Vector3(-3.37f, 1.523f, .10f), new Vector3(.49f, .912f, 3.13f)
        };
        return config.clues.Select((clue, index) =>
        {
            var root = At(clue.id, world, positions[index]);
            var left = Box("折页左", root, new Vector3(-.112f, 0, 0), new Vector3(.227f, .036f, .30f), paper);
            var right = Box("折页右", root, new Vector3(.112f, .004f, 0), new Vector3(.227f, .033f, .30f), paper);
            left.localRotation = Quaternion.Euler(0, 0, -3);
            right.localRotation = Quaternion.Euler(0, 0, 4);
            root.localRotation = Quaternion.Euler(0, index == 1 ? 90 : -11, 0);
            clueOutlines.AddRange(RoomVisuals.Outline(root, blueOutline));
            var interactable = root.gameObject.AddComponent<ClueInteractable>();
            interactable.clue = clue;
            interactable.bubbleOffset = Vector3.up * .30f;
            return interactable;
        }).ToArray();
    }
}
