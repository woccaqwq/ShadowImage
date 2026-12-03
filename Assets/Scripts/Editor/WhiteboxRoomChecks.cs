using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class WhiteboxRoomChecks
{
    const string PendingPlayCheck = "WhiteboxRoomChecks.PendingPlayCheck";
    const string LevelData = "Assets/RoomMVP/Levels/L0/";
    static int checks;
    static IEnumerator playSteps;
    static double deadline;

    [MenuItem("Tools/Whitebox Room/Run checks")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            checks = 0;
            var room = OpenRoom();
            ValidateScene(room);
            ValidateRules(room);
            ValidateAuthoringKit();
            Debug.Log("WHITEBOX_ROOM_CHECKS_PASS " + checks);
        }
        finally
        {
            if (!Application.isBatchMode && previous.Any(scene => scene.isLoaded && !string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Whitebox room: " + message);
        checks++;
    }

    static RoomFlowController OpenRoom(string path = WhiteboxRoomBuilder.ScenePath)
    {
        var scene = EditorSceneManager.OpenScene(path);
        foreach (var root in scene.GetRootGameObjects())
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                throw new InvalidOperationException("Missing script on " + child.name);
            foreach (var component in child.GetComponents<Component>())
                ValidateReferences(component);
        }
        Check(true, "Scene has no missing script or serialized reference");
        var room = Object.FindObjectOfType<RoomFlowController>();
        Check(room, "Missing flow controller");
        return room;
    }

    static void ValidateAuthoringKit()
    {
        const string kit = "Assets/RoomMVP/Prefabs";
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { kit }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
            {
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                    "Missing prefab script: " + path);
                foreach (var component in child.GetComponents<Component>()) ValidateReferences(component);
            }
            Check(!AssetDatabase.GetDependencies(path).Any(p => p.StartsWith("Assets/RoomMVP/Levels/")),
                "Shared prefab contains level data: " + path);
        }
        var template = OpenRoom(WhiteboxRoomBuilder.TemplatePath);
        Check(template.player && template.ui && template.roomFill && template.workbench && template.spawn &&
            template.interactor && template.treatment && template.titleCamera && template.dialogueCamera &&
            template.player.view && template.ui.canvas && template.ui.previews && template.workbench.rules.operationPlane,
            "Template systems are fully wired");
        Check(template.config.groups.Length == 0 && template.anchors.Length == 0 && template.workbench.puzzles.Length == 0 &&
            template.collectibles.Length == 0 && template.clues.Length == 0 &&
            (template.config.lights?.Length ?? 0) == 0 && (template.lights?.Length ?? 0) == 0,
            "Template is an empty authored room");
        Check(!AssetDatabase.GetDependencies(WhiteboxRoomBuilder.TemplatePath).Any(p => p.StartsWith(LevelData, StringComparison.Ordinal)),
            "Template has no L0 dependencies");
        var id = "KitCheck_" + Guid.NewGuid().ToString("N");
        var scenePath = "Assets/Scenes/" + id + ".unity";
        try
        {
            WhiteboxRoomBuilder.CreateLevel(scenePath);
            var created = OpenRoom(scenePath);
            Check(created.config.id == id && AssetDatabase.GetAssetPath(created.config) ==
                "Assets/RoomMVP/Levels/" + id + "/Patient Room.asset", "New level owns its configuration");
            Check(PrefabUtility.IsPartOfPrefabInstance(created) && PrefabUtility.IsPartOfPrefabInstance(created.workbench),
                "New level uses reusable systems");
        }
        finally
        {
            EditorSceneManager.OpenScene(WhiteboxRoomBuilder.ScenePath);
            AssetDatabase.DeleteAsset(scenePath);
            AssetDatabase.DeleteAsset("Assets/RoomMVP/Levels/" + id);
        }
    }

    static void ValidateReferences(Object asset)
    {
        var property = new SerializedObject(asset).GetIterator();
        while (property.Next(true))
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference &&
                property.objectReferenceInstanceIDValue != 0 && !property.objectReferenceValue)
                throw new InvalidOperationException("Missing reference " + asset.name + " / " + property.propertyPath);
        }
    }

    static void ValidateScene(RoomFlowController room)
    {
        Check(room.config && room.player && room.player.view && room.player.look && room.spawn, "Player and config required");
        Check(room.interactor && room.treatment && room.treatment.filter && room.roomFill, "Exploration references required");
        Check(room.titleCamera && room.dialogueCamera && room.titleCamera.enabled && !room.dialogueCamera.enabled,
            "Title/dialogue cameras in expected initial states");
        Check(room.ui && room.ui.canvas && room.ui.previews && room.ui.previews.previewCamera &&
              Object.FindObjectOfType<StandaloneInputModule>(), "UGUI and 3D preview references required");
        ValidateReferences(room.config);
        Check(room.config.id == "L0", "Room ID is L0");
        ValidateLevelAssetName(room.config, "L0_PatientRoom");
        var world = GameObject.Find("L0_患者房间 · 林屿");
        Check(world && world.transform.Find("L0_Light_01") && world.transform.Find("L0_Light_02"),
            "Room root and light nodes use L0 names");
        Check(room.config.items.Length == 6 && room.collectibles.Length == 6 &&
            room.config.clues.Length == 3 && room.config.groups.Length == 2 &&
            room.config.dialogue.Length >= 5, "Expected room content is configured");
        Check(room.config.items.Select(item => item.id).ToHashSet().SetEquals(Enumerable.Range(1, 6).Select(i => $"L0_Item_{i:00}")) &&
            room.config.items.Where(item => item.initiallyUnlocked).Select(item => item.id)
                .SequenceEqual(new[] { "L0_Item_01", "L0_Item_02" }), "Expected L0 item IDs and two initial objects");
        Check(!AssetDatabase.GetDependencies(WhiteboxRoomBuilder.ScenePath).Any(path =>
            path == "Assets/RoomMVP/Prefabs/Interactables/MemorySphere.prefab" ||
            path == "Assets/Prefabs/PuzzlePieces/Sphere.prefab"), "L0 has no sphere prefab dependencies");
        Check(room.config.clues.Select(clue => clue.id).ToHashSet().SetEquals(Enumerable.Range(1, 3).Select(i => $"L0_Clue_{i:00}")),
            "Expected L0 clue IDs");
        Check(room.config.groups.Select(group => group.id).SequenceEqual(new[] { "L0_Shadow_A", "L0_Shadow_B" }),
            "Expected L0 projection group IDs");
        var light = room.config.lights.Single();
        var lightSwitch = room.lights.Single();
        var pendant = world.transform.Find(light.id);
        ValidateReferences(light);
        ValidateLevelAssetName(light, "L0_Light_02");
        Check(light.id == "L0_Light_02" && !light.initiallyOn && !light.canTurnOff && light.prerequisites.Length == 0 &&
            !string.IsNullOrWhiteSpace(light.turnOnNotice), "Pendant is initially off and can be switched on immediately once");
        Check(lightSwitch.lightConfig == light && lightSwitch.interactionCollider &&
            Mathf.Abs(lightSwitch.transform.position.y - 1.35f) < .1f && !lightSwitch.transform.IsChildOf(pendant) &&
            lightSwitch.outlines.Length > 0 && lightSwitch.outlines.All(renderer => renderer && renderer.name == "轮廓") &&
            PrefabUtility.IsPartOfPrefabInstance(lightSwitch), "Reusable wall switch is wired at eye level");
        var point = lightSwitch.controlledLights.Single();
        var emitter = lightSwitch.emissiveRenderers.Single();
        Check(point && point.type == LightType.Point && point.transform.IsChildOf(pendant) && !point.enabled &&
            emitter && emitter.transform.IsChildOf(pendant) && !emitter.enabled, "Pendant point light and emitter are saved off");
        var a = room.config.groups[0];
        var b = room.config.groups[1];
        Check(a.unlockItems.SequenceEqual(room.config.items.Where(item => !item.initiallyUnlocked).Select(item => item.id)) &&
            b.lightEuler == Vector3.zero, "A unlocks the four B pieces together and B uses a frontal projection");
        Check(b.prerequisites.SequenceEqual(new[] { "L0_Shadow_A" }) && b.requiredLights.SequenceEqual(new[] { light.id }) &&
            !string.IsNullOrWhiteSpace(b.lockedHint) && !string.IsNullOrWhiteSpace(b.unlitHint) && b.lockedHint != b.unlitHint,
            "B requires both A and the pendant and has distinct hints");
        foreach (var item in room.config.items)
        {
            ValidateReferences(item);
            ValidateLevelAssetName(item, item.id);
            var view = room.collectibles.Single(candidate => candidate && candidate.item == item);
            Check(item.prefab && !string.IsNullOrWhiteSpace(item.description) && view.name == item.id &&
                view.gameObject.activeSelf == item.initiallyUnlocked && view.bubbleOffset == Vector3.up * .32f &&
                view.outlines.All(outline => outline), "Saved item view matches its configuration: " + item.id);
            var piece = view.GetComponentInChildren<PuzzlePiece>(true);
            Check(piece && piece.group == item.group && piece.transform.localScale == Vector3.one * item.scale,
                "Saved item geometry matches its configuration: " + item.id);
            if (!item.initiallyUnlocked)
            {
                var geometry = piece.transform.Find("Geometry").GetComponent<MeshFilter>();
                var size = Vector3.Scale(geometry.sharedMesh.bounds.size, geometry.transform.lossyScale);
                Check(Vector3.Distance(size, Vector3.one * .60f) < .001f, "Stage two item measures 0.60 m: " + item.id);
            }
        }
        foreach (var clue in room.config.clues)
        {
            ValidateReferences(clue);
            ValidateLevelAssetName(clue, clue.id);
            Check(!string.IsNullOrWhiteSpace(clue.body) && room.clues.Count(view => view && view.name == clue.id && view.clue == clue) == 1,
                "Clue world view and text required: " + clue.id);
        }
        var workbench = room.workbench;
        Check(workbench && workbench.rules && workbench.rules.operationPlane && workbench.rules.puzzleLight &&
            workbench.comparison && workbench.whiteMaterial && workbench.warmMaterial && workbench.outlineMaterial,
            "Workbench references required");
        Check(workbench.stagingAnchors.Length >= room.config.items.Length && workbench.stagingAnchors.All(anchor => anchor),
            "Each item has an available staging anchor");
        Check(workbench.transform.position.y < -50 && workbench.workbenchCamera.clearFlags == CameraClearFlags.Depth &&
            workbench.workbenchCamera.cullingMask == workbench.workbenchLayer.value &&
            (room.player.view.cullingMask & workbench.workbenchLayer.value) == 0, "Isolated overlay camera");
        Check(workbench.shadowCompareCamera.targetTexture == workbench.comparison &&
            workbench.shadowCompareCamera.cullingMask == 1 << workbench.shadowLayer &&
            workbench.rules.puzzleLight.cullingMask == 1 << workbench.shadowLayer, "Isolated projection camera/light");
        foreach (var group in room.config.groups)
        {
            ValidateReferences(group);
            var anchor = room.anchors.Single(entry => entry.group == group);
            var puzzle = workbench.puzzles.Single(entry => entry.group == group);
            Check(anchor.name == group.id && anchor.dashed && anchor.lockIcon && anchor.manifestation && anchor.interactionCollider &&
                anchor.manifestationLight, "Anchor references required: " + group.id);
            Check(group.targetSilhouette && group.completedImage &&
                group.targetSilhouette.GetPixels32().Any(pixel => pixel.a > 0) &&
                puzzle.slots.Length == (group == a ? 2 : 4) &&
                puzzle.slots.All(slot => slot && slot.allowedGroup && slot.transform.parent &&
                    slot.transform.parent.name == "参考解 " + group.id), "Projection imagery and slots required: " + group.id);
            ValidateLevelAssetName(group, group.id);
            ValidateLevelAssetName(group.targetSilhouette, group.id + "_Silhouette");
            ValidateLevelAssetName(group.completedImage, group.id + "_Completed");
        }
        foreach (string name in new[] { "Outline", "Dashed", "Camera Treatment", "Projection Receiver", "Stylized Title Backdrop" })
        {
            var shader = Shader.Find("RoomMVP/" + name);
            Check(shader && !ShaderUtil.ShaderHasError(shader), "Shader compiles: " + name);
        }
    }

    static void ValidateLevelAssetName(Object asset, string name)
    {
        Check(asset.name == name && AssetDatabase.GetAssetPath(asset) == LevelData + name + ".asset",
            "Expected L0 asset name and path: " + name);
    }

    static void ValidateRules(RoomFlowController room)
    {
        var config = room.config;
        var pool = new RoomInventoryPool(config.items);
        var stages = new StageProgressionManager(config, pool);
        var workbench = room.workbench;
        var a = config.groups[0];
        var b = config.groups[1];
        var light = config.lights.Single();
        var start = config.items.Where(item => item.initiallyUnlocked).Select(item => item.id).ToArray();
        var later = config.items.Where(item => !item.initiallyUnlocked).Select(item => item.id).ToArray();
        try
        {
            Check(stages.CanOpen(a) && !stages.IsLit(light.id) && stages.CanToggleLight(light) &&
                stages.GetBlockReason(b) == ProjectionBlockReason.Prerequisites, "B starts locked with the pendant off");
            Check(stages.SetLight(light, true) && stages.IsLit(light.id) && !stages.SetLight(light, false) &&
                stages.GetBlockReason(b) == ProjectionBlockReason.Prerequisites, "Early lighting cannot bypass A");
            stages.Reset();
            Check(!stages.IsLit(light.id), "Stage reset restores the initial pendant state");
            Check(later.All(id => pool.State(id) == MemoryItemState.Locked && !pool.Collect(id)), "Locked items cannot be collected");
            Check(!stages.Manifest(b, start), "Locked group cannot consume items");
            Check(start.All(id => pool.State(id) == MemoryItemState.WorldCollectible && pool.Collect(id) && !pool.Collect(id)),
                "Collection moves each world item once");
            Check(pool.Available.Select(item => item.id).SequenceEqual(start), "Pool is in config order");
            Check(!pool.Consume(new[] { start[0], later[0] }) && pool.State(start[0]) == MemoryItemState.AvailableInPool,
                "Invalid consumption is atomic");
            workbench.Open(a, pool.Available);
            Check(workbench.DisplayedItems.SequenceEqual(start), "A displays all available items");
            Check(start.All(id => !workbench.CastsComparisonShadow(id)), "Staged pieces cast no shadows");
            foreach (var id in start)
                Check(workbench.Piece(id).GetComponentsInChildren<MeshRenderer>().All(renderer =>
                    !renderer.enabled || renderer.shadowCastingMode == ShadowCastingMode.Off), "Staging renderer isolation: " + id);

            var cube = workbench.rules.slots[0];
            var cone = workbench.rules.slots[1];
            var cubeId = start[0];
            var coneId = start[1];
            var origin = workbench.Piece(cubeId).transform.position;
            var outside = workbench.rules.operationPlane.position + Vector3.right * 7;
            Place(workbench, cubeId, outside, Quaternion.identity, PuzzlePlacementRules.Placement.Outside);
            Check(workbench.Piece(cubeId).transform.position == origin && !workbench.CastsComparisonShadow(cubeId),
                "Outside placement returns to staging");
            Place(workbench, cubeId, cube.transform.position, Quaternion.Euler(90, 90, 0), PuzzlePlacementRules.Placement.Snap);
            Check(cube.Occupant == workbench.Piece(cubeId) && workbench.CastsComparisonShadow(cubeId),
                "Symmetric cube snaps and casts shadow");
            Place(workbench, cubeId, outside, Quaternion.identity, PuzzlePlacementRules.Placement.Outside);
            Check(cube.Occupant == workbench.Piece(cubeId) && workbench.CastsComparisonShadow(cubeId),
                "Outside placement restores prior occupied slot");
            Place(workbench, coneId, cone.transform.position, Quaternion.Euler(180, 0, 0), PuzzlePlacementRules.Placement.Free);
            Check(!cone.Occupant && workbench.CastsComparisonShadow(coneId), "Wrong orientation permits free placement only");
            Check(workbench.BeginGrab(coneId), "Start exit during rollback");
            workbench.MoveHeld(outside, Quaternion.identity);
            workbench.PlaceHeld();
            workbench.Advance(.09f);
            workbench.Close();
            workbench.Open(b, pool.Available);
            Check(!cube.Occupant && !cone.Occupant && workbench.DisplayedItems.SequenceEqual(start) &&
                workbench.Piece(cubeId).transform.position == origin, "Both benches use the same staging area");
            Check(workbench.BeginGrab(cubeId), "Switch bench during drag");
            workbench.Open(a, pool.Available);
            Check(start.All(id => !workbench.CastsComparisonShadow(id)), "Free and snapped placements reset on exit");
            Place(workbench, cubeId, cube.transform.position, cube.transform.rotation, PuzzlePlacementRules.Placement.Snap);
            Place(workbench, coneId, cone.transform.position, Quaternion.Euler(0, 73, 0), PuzzlePlacementRules.Placement.Snap);
            Check(workbench.Solved && workbench.Revealing && workbench.Reveal == 0, "A enters timed color reveal");
            workbench.Advance(RoomWorkbench.RevealDuration);
            Check(workbench.Reveal == 1 && stages.Manifest(a, workbench.SolutionItems), "A manifests after reveal");
            Check(pool.State(cubeId) == MemoryItemState.Consumed && pool.State(coneId) == MemoryItemState.Consumed,
                "A consumes its two solved pieces");
            Check(stages.IsComplete(a.id) && stages.GetBlockReason(a) == ProjectionBlockReason.Completed &&
                later.Length == 4 && later.All(id => pool.State(id) == MemoryItemState.WorldCollectible),
                "A releases all four B pieces together");
            Check(pool.Collect(later[0]) && stages.GetBlockReason(b) == ProjectionBlockReason.LightRequired &&
                !stages.Manifest(b, new[] { later[0] }) && pool.State(later[0]) == MemoryItemState.AvailableInPool,
                "B cannot consume the collected cube with the pendant off");
            Check(stages.SetLight(light, true) && stages.CanOpen(b), "Lighting the pendant after A opens B");
            Check(pool.Archive.Count == 0 && !pool.Unread, "Manifestation leaves the clue archive and unread flag untouched");
            foreach (var id in later.Skip(1)) Check(pool.Collect(id), "Collect stage two cone: " + id);
            workbench.Open(b, pool.Available);
            Check(workbench.DisplayedItems.SequenceEqual(later), "B stages all four new pieces");
            var slots = workbench.rules.slots;
            var cones = later.Skip(1).Select(workbench.Piece).ToArray();
            Check(slots[0].Accepts(workbench.Piece(later[0])) && !cones.Any(slots[0].Accepts) &&
                slots.Skip(1).All(slot => !slot.Accepts(workbench.Piece(later[0])) && cones.All(slot.Accepts)),
                "All three cones are interchangeable and the cube has its own slot");
            var horizontal = slots[1].transform;
            Place(workbench, later[3], horizontal.position, horizontal.rotation * Quaternion.Euler(0, 0, 180),
                PuzzlePlacementRules.Placement.Free);
            Check(!slots[1].Occupant, "The horizontal cone cannot snap with its tip reversed");
            Place(workbench, later[3], horizontal.position, horizontal.rotation * Quaternion.Euler(0, 73, 0),
                PuzzlePlacementRules.Placement.Snap);
            Check(slots[1].Occupant == cones[2], "A swapped cone snaps after rotation around its axis");
            Check(workbench.BeginGrab(later[1]), "Grab the next cone");
            workbench.MoveHeld(slots[2].transform.position, slots[2].transform.rotation);
            Check(workbench.PlaceHeld() == PuzzlePlacementRules.Placement.Snap && slots[2].ReservedBy == cones[0],
                "Pending cone snap reserves a slot");
            workbench.ResetGroup();
            workbench.Advance(1);
            Check(slots.All(slot => !slot.Occupant && !slot.ReservedBy) &&
                workbench.DisplayedItems.All(id => !workbench.CastsComparisonShadow(id)), "Reset cancels snap and removes all shadows");
            Check(stages.IsComplete(a.id) && pool.State(cubeId) == MemoryItemState.Consumed &&
                later.All(id => pool.State(id) == MemoryItemState.AvailableInPool), "Reset leaves A and inventory intact");
            var solution = new[] { later[0], later[3], later[1], later[2] };
            for (int i = 0; i < slots.Length; i++)
                Place(workbench, solution[i], slots[i].transform.position, slots[i].transform.rotation, PuzzlePlacementRules.Placement.Snap);
            Check(workbench.Solved && stages.Manifest(b, workbench.SolutionItems) && stages.Complete &&
                !pool.Available.Any(), "Swapped solution completes B and empties the pool");
        }
        finally
        {
            workbench.ResetAll();
        }
        ValidateReusableLightRules();
    }

    static void ValidateReusableLightRules()
    {
        var config = ScriptableObject.CreateInstance<PatientRoomConfig>();
        var light = ScriptableObject.CreateInstance<RoomLightConfig>();
        try
        {
            var pool = new RoomInventoryPool(Array.Empty<MemoryItemConfig>());
            config.lights = null;
            var stages = new StageProgressionManager(config, pool);
            light.id = "Test light";
            light.initiallyOn = true;
            light.canTurnOff = true;
            light.prerequisites = new[] { "Test group" };
            config.lights = new[] { light };
            stages.Reset();
            Check(stages.IsLit(light.id) && !stages.SetLight(light, false),
                "Initially lit sources respect toggle prerequisites");
            light.prerequisites = null;
            Check(stages.SetLight(light, false) && !stages.IsLit(light.id) && stages.SetLight(light, true),
                "Reusable switches support turning a light off and back on");
            stages.SetLight(light, false);
            Check(new StageProgressionManager(config, pool).IsLit(light.id), "Stage construction honors initiallyOn");
            stages.Reset();
            Check(stages.IsLit(light.id), "Stage reset restores initially lit sources");
        }
        finally
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(light);
        }
    }

    static void Place(RoomWorkbench workbench, string id, Vector3 position, Quaternion rotation,
        PuzzlePlacementRules.Placement result)
    {
        Check(workbench.BeginGrab(id), "Grab " + id);
        workbench.MoveHeld(position, rotation);
        Check(workbench.PlaceHeld() == result, "Placement " + id + " should be " + result);
        workbench.Advance(.25f);
    }

    [MenuItem("Tools/Whitebox Room/Run Play Mode checks")]
    public static void RunPlayMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        OpenRoom();
        SessionState.SetBool(PendingPlayCheck, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void AttachPlayCallback()
    {
        EditorApplication.playModeStateChanged -= PlayModeChanged;
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    static void PlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingPlayCheck, false)) return;
        SessionState.SetBool(PendingPlayCheck, false);
        checks = 0;
        deadline = EditorApplication.timeSinceStartup + 35;
        playSteps = PlayRoom();
        EditorApplication.update += TickPlayCheck;
    }

    static void TickPlayCheck()
    {
        try
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Whitebox play check did not finish");
            if (playSteps.MoveNext()) return;
            Debug.Log("WHITEBOX_ROOM_PLAY_CHECKS_PASS " + checks);
            EndPlayCheck(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EndPlayCheck(1);
        }
    }

    static void EndPlayCheck(int code)
    {
        EditorApplication.update -= TickPlayCheck;
        playSteps = null;
        if (Application.isBatchMode) EditorApplication.Exit(code);
        else EditorApplication.ExitPlaymode();
    }

    static IEnumerator PlayRoom()
    {
        yield return null;
        var room = Object.FindObjectOfType<RoomFlowController>();
        Check(room && room.State == RoomFlowController.Mode.Title && room.player.ExternalInputBlocked, "Title blocks movement");
        var lightSwitch = room.lights.Single();
        var a = room.config.groups[0];
        var b = room.config.groups[1];
        var anchorB = room.anchors[1];
        var switchEye = new Vector3(3.16f, 1.65f, 2.12f);
        var cabinetEye = new Vector3(1.79f, 1.65f, 2.12f);
        CheckLightState(room, lightSwitch, false);
        CheckAnchorMarker(anchorB, true);
        room.StartTreatment();
        Check(InteractFrom(room, lightSwitch, switchEye, "[F] 打开房间吊灯") == lightSwitch,
            "Player can operate the wall switch before solving A");
        CheckLightState(room, lightSwitch, true);
        Check(NoticeIsVisible(room, lightSwitch.lightConfig.turnOnNotice), "Switch displays the lighting notice");
        CheckBlockedAnchor(room, anchorB, cabinetEye, "[F] 查看锁定条件", b.lockedHint);
        room.Pause();
        InvokeButton(room.ui.canvas, "返回标题");
        Check(room.State == RoomFlowController.Mode.Title, "Pause returns to the title");
        CheckLightState(room, lightSwitch, false);
        CheckAnchorMarker(anchorB, true);
        var titleText = room.ui.canvas.GetComponentsInChildren<Text>().Single(text => text.text == "浮光掠影");
        Check(titleText.font && titleText.font.HasCharacter('浮') && titleText.font.HasCharacter('掠'), "Chinese glyphs");
        Capture(room, "01-title");
        var speed = typeof(FirstPersonPlayer).GetField("verticalSpeed",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        speed.SetValue(room.player, -18f);
        InvokeButton(room.ui.canvas, "开始治疗");
        Check((float)speed.GetValue(room.player) == 0, "New treatment resets falling velocity");
        Check(room.State == RoomFlowController.Mode.Explore3D && !room.player.ExternalInputBlocked, "Start enters exploration");
        var spawnView = room.player.view.transform.position;
        var anchorA = room.anchors[0];
        Check(Aim(room, anchorA, spawnView, true) == anchorA, "Spawn can aim at the desk anchor");
        room.ui.SetAim(anchorA.Prompt(room), room.player.view.WorldToViewportPoint(anchorA.BubblePosition));
        Capture(room, "02-explore");
        room.player.look.ResetPitch(room.player.view);
        room.ui.SetAim(null, default);
        room.Pause();
        Capture(room, "08-pause");
        Check(room.State == RoomFlowController.Mode.Pause && room.player.ExternalInputBlocked, "Pause blocks movement");
        InvokeButton(room.ui.canvas, "继续治疗");
        Check(room.State == RoomFlowController.Mode.Explore3D, "Resume returns to exploration");

        CheckLightState(room, lightSwitch, false);
        CheckBlockedAnchor(room, anchorB, cabinetEye, "[F] 查看锁定条件", b.lockedHint);
        var clueEyes = new[]
        {
            spawnView, new Vector3(-2.35f, 1.65f, .10f), new Vector3(.49f, 1.65f, 2.24f)
        };
        for (int i = 0; i < room.clues.Length; i++)
            Check(Aim(room, room.clues[i], clueEyes[i]) == room.clues[i], "Clue is reachable: " + room.clues[i].clue.id);
        Aim(room, room.clues[0], spawnView).Interact(room);
        Capture(room, "03-clue");
        Check(room.State == RoomFlowController.Mode.ClueReaderUI && room.Pool.Archive.SequenceEqual(new[] { room.clues[0].clue }),
            "Clue reader opens and archives");
        room.ClosePanel();
        CheckExploreInput(room);
        Check(room.Pool.Archive.SequenceEqual(new[] { room.clues[0].clue }), "Repeated blue clue recorded once");
        var itemEyes = new[]
        {
            new Vector3(-2.38f, 1.65f, -.39f), new Vector3(-1.90f, 1.65f, 2.15f),
            new Vector3(-1.25f, 1.65f, 2.15f), new Vector3(2.65f, 1.65f, 2.10f),
            new Vector3(-2.38f, 1.65f, -.41f), new Vector3(-2.28f, 1.65f, 2.15f)
        };
        Check(room.collectibles.Where(view => view.gameObject.activeInHierarchy).Select(view => view.item.id)
            .SequenceEqual(new[] { "L0_Item_01", "L0_Item_02" }), "Only the two A pieces are visible during initial exploration");
        foreach (var pair in room.collectibles.Select((view, index) => (view, index)).Where(pair => pair.view.item.initiallyUnlocked))
        {
            var target = Aim(room, pair.view, itemEyes[pair.index]);
            Check(target == pair.view, "Memory object is reachable: " + pair.view.item.id);
            target.Interact(room);
        }
        room.OpenInventory();
        Capture(room, "04a-items");
        Check(room.State == RoomFlowController.Mode.InventoryUI && room.ui.InventoryItems.Count() == 2 && room.player.ExternalInputBlocked,
            "Backpack displays two collected items");
        InvokeButton(room.ui.canvas, "线索");
        Capture(room, "04b-archive");
        Check(!room.Pool.Unread && room.ui.canvas.GetComponentsInChildren<ScrollRect>().Length == 1, "Archive tab shows scroll list");
        room.ClosePanel();
        Check(room.OpenGroup(a) && room.State == RoomFlowController.Mode.PuzzleWorkbenchUI && room.player.ExternalInputBlocked,
            "Approach opens A");
        Check(lightSwitch.outlines.All(renderer => !renderer.enabled), "Workbench hides the wall switch outline");
        var workbench = room.workbench;
        var first = workbench.rules.slots;
        CheckWorkbenchControls(room);
        CheckLowQualityProjection(room, a);
        var baseline = ReadProjection(workbench);
        Capture(room, "05a-workbench");
        Place(workbench, "L0_Item_01", first[0].transform.position, first[0].transform.rotation, PuzzlePlacementRules.Placement.Snap);
        var shadow = ReadProjection(workbench);
        ValidateRenderedShadow(a, baseline, shadow);
        workbench.BeginGrab("L0_Item_02");
        workbench.MoveHeld(first[1].transform.position, first[1].transform.rotation);
        workbench.PlaceHeld();
        workbench.Advance(.08f);
        Check(first[1].ReservedBy && !workbench.Revealing, "Final snap pending");
        InvokeButton(room.ui.canvas, "返回");
        workbench.Advance(1);
        Check(room.State == RoomFlowController.Mode.Explore3D && !room.Stages.IsComplete(a.id) &&
            first.All(s => !s.Occupant && !s.ReservedBy) && room.Pool.Available.Count() == 2, "Exit cancels final snap");
        Check(room.OpenGroup(a) && workbench.DisplayedItems.All(id => !workbench.CastsComparisonShadow(id)),
            "Reopening starts from clean staging");
        Place(workbench, "L0_Item_01", first[0].transform.position, first[0].transform.rotation, PuzzlePlacementRules.Placement.Snap);
        Place(workbench, "L0_Item_02", first[1].transform.position, first[1].transform.rotation, PuzzlePlacementRules.Placement.Snap);
        room.AdvanceWorkbench(RoomWorkbench.RevealDuration * .85f);
        room.ClosePanel();
        Check(room.State == RoomFlowController.Mode.PuzzleWorkbenchUI &&
            !room.ui.canvas.GetComponentsInChildren<Button>().Single(button => button.name == "返回").interactable,
            "Reveal blocks both exit paths");
        Capture(room, "05b-reveal");
        room.AdvanceWorkbench(RoomWorkbench.RevealDuration);
        Check(room.State == RoomFlowController.Mode.Transition && room.anchors[0].manifestation.gameObject.activeSelf &&
            anchorB.lockIcon.activeSelf && !room.anchors[0].interactionCollider.enabled,
            "A manifests while B still needs the pendant");
        while (room.State == RoomFlowController.Mode.Transition) yield return null;
        Capture(room, "06-manifestation");
        var later = room.collectibles.Select((view, index) => (view, index))
            .Where(pair => !pair.view.item.initiallyUnlocked).ToArray();
        Check(later.Length == 4 && later.All(pair => pair.view.gameObject.activeInHierarchy),
            "A manifests and all four B pieces appear with the pendant still off");
        CheckBlockedAnchor(room, anchorB, cabinetEye, "[F] 查看照明条件", b.unlitHint);
        Check(lightSwitch.outlines.All(renderer => renderer.enabled), "Exploration restores the available switch outline");
        Check(InteractFrom(room, lightSwitch, switchEye, "[F] 打开房间吊灯") == lightSwitch,
            "Player can reach the wall switch after solving A");
        CheckLightState(room, lightSwitch, true);
        Check(NoticeIsVisible(room, lightSwitch.lightConfig.turnOnNotice), "Switch confirms the pendant is on");
        CheckAnchorMarker(anchorB, false);
        foreach (var pair in later)
        {
            var target = Aim(room, pair.view, itemEyes[pair.index]);
            Check(target == pair.view, "Stage two object is reachable: " + pair.view.item.id);
            target.Interact(room);
        }
        room.OpenInventory();
        Check(room.ui.InventoryItems.SequenceEqual(later.Select(pair => pair.view.item)), "Backpack displays exactly the four B pieces");
        room.ClosePanel();
        Check(InteractFrom(room, anchorB, cabinetEye, "[F] 进入光影拼合") == anchorB &&
            room.State == RoomFlowController.Mode.PuzzleWorkbenchUI && workbench.Group == b,
            "A and the pendant enable entry into B from exploration");
        var second = workbench.rules.slots;
        var baselineB = ReadProjection(workbench);
        var solutionB = new[] { "L0_Item_03", "L0_Item_06", "L0_Item_04", "L0_Item_05" };
        for (int i = 0; i < second.Length - 1; i++)
            Place(workbench, solutionB[i], second[i].transform.position, second[i].transform.rotation, PuzzlePlacementRules.Placement.Snap);
        ValidateRenderedShadow(b, baselineB, ReadProjection(workbench));
        workbench.ResetGroup();
        Check(second.All(slot => !slot.Occupant && !slot.ReservedBy) && baselineB.SequenceEqual(ReadProjection(workbench)) &&
            room.anchors[0].manifestation.gameObject.activeSelf, "Reset clears B placements and shadows while preserving manifested A");
        for (int i = 0; i < second.Length; i++)
            Place(workbench, solutionB[i], second[i].transform.position, second[i].transform.rotation, PuzzlePlacementRules.Placement.Snap);
        ValidateRenderedShadow(b, baselineB, ReadProjection(workbench));
        room.AdvanceWorkbench(RoomWorkbench.RevealDuration);
        Check(room.Stages.Complete && !room.Pool.Available.Any(), "Completing B consumes every remaining item");
        float finalMemoryStart = Time.unscaledTime;
        while (room.State == RoomFlowController.Mode.Transition)
        {
            if (Time.unscaledTime - finalMemoryStart < 4.7f)
                if (!room.ui.canvas.GetComponentsInChildren<Text>().Any(label => label.text.Contains(b.memory)))
                    throw new InvalidOperationException("Final memory disappeared early");
            yield return null;
        }
        Check(Time.unscaledTime - finalMemoryStart >= 4.75f, "Final memory remains readable for its duration");
        Check(room.State == RoomFlowController.Mode.ConsciousnessDialogueUI && room.dialogueCamera.enabled &&
            room.anchors.All(anchor => anchor.manifestation.gameObject.activeSelf && !anchor.interactionCollider.enabled) &&
            lightSwitch.outlines.All(renderer => !renderer.enabled) && room.clueOutlines.All(renderer => !renderer.enabled),
            "Both manifestations and closing dialogue");
        Capture(room, "07-dialogue");
        foreach (var line in room.config.dialogue)
        {
            Check(room.ui.canvas.GetComponentsInChildren<Text>().Any(text => text.text == line), "Dialogue line is displayed");
            room.AdvanceDialogue();
        }
        while (room.State == RoomFlowController.Mode.Transition) yield return null;
        Check(room.State == RoomFlowController.Mode.Title && !room.Stages.Complete && room.Pool.Archive.Count == 0 &&
            !room.Pool.Available.Any() && room.anchors.All(anchor => !anchor.manifestation.gameObject.activeSelf),
            "Treatment ends at a clean title");
        CheckLightState(room, lightSwitch, false);
        CheckAnchorMarker(anchorB, true);
        InvokeButton(room.ui.canvas, "开始治疗");
        CheckLightState(room, lightSwitch, false);
        CheckBlockedAnchor(room, anchorB, cabinetEye, "[F] 查看锁定条件", b.lockedHint);
    }

    static void CheckLightState(RoomFlowController room, RoomLightInteractable lightSwitch, bool lit)
    {
        Check(room.Stages.IsLit(lightSwitch.lightConfig.id) == lit &&
            lightSwitch.controlledLights.All(light => light.enabled == lit) &&
            lightSwitch.emissiveRenderers.All(renderer => renderer.enabled == lit) &&
            lightSwitch.interactionCollider.enabled == !lit && lightSwitch.outlines.All(renderer => renderer.enabled == !lit),
            "Pendant light, emitter and one-use switch match the room state");
    }

    static void CheckAnchorMarker(WhiteboxAnchor anchor, bool locked)
    {
        var properties = new MaterialPropertyBlock();
        anchor.dashed.GetComponentInChildren<LineRenderer>().GetPropertyBlock(properties);
        var current = properties.GetColor("_Color");
        properties.SetColor("_Color", locked ? new Color(.38f, .40f, .43f) : new Color(.67f, .67f, .67f));
        var expected = properties.GetColor("_Color");
        Check(anchor.interactionCollider.enabled && anchor.dashed.gameObject.activeSelf && anchor.lockIcon.activeSelf == locked &&
            (locked ? current == expected : current.r >= expected.r && current.r == current.g && current.g == current.b),
            locked ? "B shows dark dashed lines and a lock" : "B shows pulsing white dashed lines without a lock");
    }

    static bool NoticeIsVisible(RoomFlowController room, string message) => room.ui.canvas.transform.Find("通知")
        .GetComponentsInChildren<Text>().Any(label => label.text == message);

    static void CheckBlockedAnchor(RoomFlowController room, WhiteboxAnchor anchor, Vector3 eye, string prompt, string notice)
    {
        CheckAnchorMarker(anchor, true);
        Check(InteractFrom(room, anchor, eye, prompt) == anchor && room.State == RoomFlowController.Mode.Explore3D &&
            NoticeIsVisible(room, notice), "Locked B shows the current blocking hint: " + notice);
    }

    static RoomInteractable InteractFrom(RoomFlowController room, RoomInteractable target, Vector3 eye, string prompt)
    {
        var camera = room.player.view.transform;
        var original = new Pose(camera.position, camera.rotation);
        try
        {
            camera.position = eye;
            camera.LookAt(target.GetComponentInChildren<Collider>().bounds.center);
            var found = room.interactor.FindTarget();
            if (found != target) return found;
            room.ProcessExploreInput(true, true, CursorLockMode.Locked, false, false);
            Check(room.ui.canvas.transform.Find("Explore3D/瞄准提示").GetComponentsInChildren<Text>()
                .Any(label => label.text.EndsWith(prompt, StringComparison.Ordinal)), "Aim displays " + prompt);
            room.ProcessExploreInput(true, true, CursorLockMode.Locked, false, true);
            return found;
        }
        finally
        {
            camera.SetPositionAndRotation(original.position, original.rotation);
        }
    }

    static void CheckExploreInput(RoomFlowController room)
    {
        var camera = room.player.view.transform;
        var original = new Pose(camera.position, camera.rotation);
        var clue = room.clues[0];
        var alternate = room.clues[1];
        var originalClue = clue.transform.position;
        var originalAlternate = alternate.transform.position;
        var eye = Vector3.right * 80;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            camera.SetPositionAndRotation(eye, Quaternion.identity);
            clue.transform.position = eye + Vector3.forward * 2 + Vector3.right * .65f;
            alternate.transform.position = eye + Vector3.back * 2;
            wall.transform.position = eye + Vector3.back * 4;
            Physics.SyncTransforms();
            Check(room.interactor.FindTarget() == clue, "Off-reticle object in facing cone is eligible");
            camera.rotation = Quaternion.Euler(0, -42, 0);
            Check(!room.interactor.FindTarget(), "Facing half-angle is enforced");
            camera.rotation = Quaternion.identity;
            clue.transform.position += Vector3.forward * 2;
            Physics.SyncTransforms();
            Check(!room.interactor.FindTarget(), "Center outside reach is rejected");
            clue.transform.position -= Vector3.forward * 2;
            wall.transform.position = eye + new Vector3(.32f, 0, 1);
            Physics.SyncTransforms();
            Check(!room.interactor.FindTarget(), "Solid furniture blocks center line of sight");
            wall.SetActive(false);
            alternate.transform.position = eye + Vector3.forward * 2.7f;
            Physics.SyncTransforms();
            Check(room.interactor.FindTarget() == alternate, "More directly facing target wins");
            room.ProcessExploreInput(true, true, CursorLockMode.Locked, false, false);
            camera.LookAt(clue.transform.position);
            foreach (var gate in new[] { (false, true, CursorLockMode.Locked), (true, false, CursorLockMode.Locked),
                                          (true, true, CursorLockMode.None) })
            {
                room.ProcessExploreInput(gate.Item1, gate.Item2, gate.Item3, false, true);
                room.ProcessExploreInput(gate.Item1, gate.Item2, gate.Item3, true, false);
                Check(room.State == RoomFlowController.Mode.Explore3D, "Focus, accepted input and capture each gate F and B");
            }
            room.ProcessExploreInput(true, true, CursorLockMode.Locked, false, true);
            Check(room.State == RoomFlowController.Mode.ClueReaderUI &&
                room.ui.canvas.GetComponentsInChildren<Text>().Any(t => t.text == clue.clue.body),
                "Interaction resamples the updated view after turning in the same frame");
            room.ClosePanel();
        }
        finally
        {
            wall.SetActive(false);
            Object.Destroy(wall);
            clue.transform.position = originalClue;
            alternate.transform.position = originalAlternate;
            camera.SetPositionAndRotation(original.position, original.rotation);
            Physics.SyncTransforms();
        }
    }

    static void CheckLowQualityProjection(RoomFlowController room, ProjectionGroupConfig group)
    {
        var bench = room.workbench;
        int original = QualitySettings.GetQualityLevel();
        try
        {
            for (int level = 0; level < 2; level++)
            {
                QualitySettings.SetQualityLevel(level, true);
                Check(QualitySettings.shadows == ShadowQuality.Disable, "Test quality disables all real-time shadows");
                bench.Open(group, Array.Empty<MemoryItemConfig>());
                var empty = ReadProjection(bench);
                Check(empty != null, "Graphics device required for projection acceptance");
                bench.Open(group, room.Pool.Available);
                Check(empty.SequenceEqual(ReadProjection(bench)), "Staged pieces leave projection pixels unchanged");
                var slot = bench.rules.slots[0];
                Place(bench, "L0_Item_01", slot.transform.position, slot.transform.rotation, PuzzlePlacementRules.Placement.Snap);
                var pixels = ReadProjection(bench);
                ValidateRenderedShadow(group, empty, pixels);
                Check(pixels.Any(pixel => pixel.r == 0 && pixel.g == 0 && pixel.b == 0), "Black projection mask");
                bench.ResetGroup();
                Check(empty.SequenceEqual(ReadProjection(bench)), "Reset removes projected silhouettes");
            }
        }
        finally { QualitySettings.SetQualityLevel(original, true); }
    }

    static void CheckWorkbenchControls(RoomFlowController room)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var name in new[] { "投影视口", "解谜操作", "返回" })
        {
            var rect = room.ui.canvas.GetComponentsInChildren<RectTransform>().Single(r => r.name == name);
            Vector3 point = rect.TransformPoint(rect.rect.center);
            Check(rect.GetComponent<Image>().raycastTarget && room.ui.BlocksWorkbenchPointer(point),
                name + " blocks pointer clicks");
        }
        var bench = room.workbench;
        var piece = bench.Piece("L0_Item_01").transform;
        var local = new Vector3(.23f, .1f, -.35f);
        var view = bench.workbenchCamera;
        view.orthographicSize = Mathf.Max(RoomWorkbench.DefaultViewSize, 3.65f / view.aspect);
        var plane = bench.rules.operationPlane;
        var cursor = plane.position;
        var grabCursor = piece.position + plane.right * local.x + plane.up * local.y;
        Check(bench.BeginGrab("L0_Item_01", grabCursor), "Off-center grab");
        var pointer = view.WorldToScreenPoint(cursor);
        bench.HandlePointer(pointer, true, true, false, false, 0);
        var center = piece.position;
        var expected = piece.rotation;
        foreach (var step in new[] { new Vector2(90, 0), new Vector2(-90, 0), new Vector2(0, 90) })
        {
            bench.HandlePointer(pointer, false, false, step.x < 0, step.x > 0, step.y);
            var start = expected;
            expected = Quaternion.AngleAxis(step.y, plane.right) * Quaternion.AngleAxis(step.x, plane.up) * expected;
            bench.Advance(.08f);
            Check(Quaternion.Angle(start, piece.rotation) > 1 && Quaternion.Angle(piece.rotation, expected) > 1 &&
                Vector3.Distance(center, piece.position) < .0001f, "Visible intermediate rotation around the piece center");
            bench.Advance(.15f);
            Check(Quaternion.Angle(expected, piece.rotation) < .1f && Vector3.Distance(center, piece.position) < .0001f,
                "Quarter turn finishes with stationary center");
        }
        bench.HandlePointer(pointer, false, false, false, true, 0);
        bench.HandlePointer(pointer, false, false, false, true, 0);
        bench.Advance(.4f);
        expected = Quaternion.AngleAxis(180, plane.up) * expected;
        Check(Quaternion.Angle(expected, piece.rotation) < .1f, "Rapid presses animate both full steps");
        var returnButton = room.ui.canvas.GetComponentsInChildren<Button>().Single(button => button.name == "返回");
        var buttonRect = (RectTransform)returnButton.transform;
        Vector2 backPoint = buttonRect.TransformPoint(buttonRect.rect.center);
        bench.HandlePointer(backPoint, room.ui.BlocksWorkbenchPointer(backPoint), true, false, false, 0);
        Check(!bench.Animating, "Click over return button cannot start out-of-bounds rollback");
        var slot = bench.rules.slots[0];
        bench.MoveHeld(slot.transform.position, Quaternion.identity);
        var slotPointer = view.WorldToScreenPoint(cursor + slot.transform.position - center);
        bench.HandlePointer(slotPointer, false, true, false, true, 0);
        bench.Advance(.05f);
        Check(!slot.ReservedBy && !slot.Occupant, "Release during rotation waits for final orientation");
        bench.Advance(.2f);
        bench.Advance(.2f);
        Check(slot.Occupant == piece.GetComponent<PuzzlePiece>(), "Deferred drop snaps at final orientation");
        bench.ResetGroup();
        var block = new MaterialPropertyBlock();
        piece.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "轮廓").GetPropertyBlock(block);
        Check(Mathf.Approximately(block.GetColor("_Color").r, 1), "Reset clears snap outline strength");
        foreach (bool exit in new[] { false, true })
        {
            var group = bench.Group;
            bench.BeginGrab("L0_Item_01");
            bench.HandlePointer(view.WorldToScreenPoint(slot.transform.position), false, true, false, true, 0);
            bench.Advance(.06f);
            if (exit) { room.ClosePanel(); room.OpenGroup(group); }
            else bench.ResetGroup();
            bench.Advance(1);
            Check(!slot.Occupant && !slot.ReservedBy &&
                bench.Piece("L0_Item_01").transform.position == bench.stagingAnchors[0].position,
                "Reset and exit cancel rotation and deferred placement");
        }
    }

    static void InvokeButton(Canvas canvas, string name)
    {
        var button = canvas.GetComponentsInChildren<Button>().Single(candidate => candidate.name == name);
        Check(button.interactable, "Button enabled: " + name);
        button.onClick.Invoke();
    }

    static RoomInteractable Aim(RoomFlowController room, RoomInteractable target, Vector3 eye, bool keepAim = false)
    {
        var camera = room.player.view.transform;
        var position = camera.position;
        var rotation = camera.rotation;
        var center = target.GetComponentInChildren<Collider>().bounds.center;
        camera.position = eye;
        camera.LookAt(center);
        var found = room.interactor.FindTarget();
        camera.position = position;
        if (!keepAim) camera.rotation = rotation;
        return found;
    }

    static Color32[] ReadProjection(RoomWorkbench workbench)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
        workbench.shadowCompareCamera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = workbench.comparison;
        var image = new Texture2D(workbench.comparison.width, workbench.comparison.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
        var pixels = image.GetPixels32();
        Object.Destroy(image);
        RenderTexture.active = previous;
        return pixels;
    }

    static void ValidateRenderedShadow(ProjectionGroupConfig group, Color32[] baseline, Color32[] shadow)
    {
        if (baseline == null)
        {
            Debug.Log("WHITEBOX_ROOM_GRAPHICS_SKIPPED null graphics device");
            return;
        }
        var target = group.targetSilhouette.GetPixels32();
        int darker = 0, aligned = 0;
        for (int i = 0; i < baseline.Length; i++)
        {
            if (baseline[i].r - shadow[i].r < 80) continue;
            darker++;
            if (target[i].a > 0) aligned++;
        }
        if (CaptureRequested)
        {
            SavePixels("projection-" + group.id + "-empty", baseline, 640, 400);
            SavePixels("projection-" + group.id + "-live", shadow, 640, 400);
            SavePixels("projection-" + group.id + "-target", target, 640, 400);
        }
        Check(darker > 1000 && aligned > darker * .86f,
            $"Live camera shadow aligns with target and has no stray shadows ({darker} dark pixels, {aligned} aligned)");
    }

    static bool CaptureRequested => Environment.GetCommandLineArgs().Contains("-room-capture");

    static void Capture(RoomFlowController room, string name)
    {
        if (!CaptureRequested || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        var canvas = room.ui.canvas;
        var background = room.titleCamera.enabled ? room.titleCamera :
            room.dialogueCamera.enabled ? room.dialogueCamera : room.player.view;
        var target = RenderTexture.GetTemporary(1280, 720, 24);
        var overlay = new GameObject("Capture UI camera", typeof(Camera)).GetComponent<Camera>();
        overlay.enabled = false;
        overlay.clearFlags = CameraClearFlags.Depth;
        overlay.cullingMask = 1 << 5;
        overlay.targetTexture = target;
        var previous = RenderTexture.active;
        try
        {
            RenderCamera(background, target);
            if (room.workbench.workbenchCamera.enabled) RenderCamera(room.workbench.workbenchCamera, target);
            RoomVisuals.SetLayer(canvas.transform, 5);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = overlay;
            canvas.planeDistance = 2;
            Canvas.ForceUpdateCanvases();
            overlay.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            WritePng(name, image);
        }
        finally
        {
            canvas.worldCamera = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(overlay.gameObject);
        }
    }

    static void RenderCamera(Camera camera, RenderTexture target)
    {
        camera.targetTexture = target;
        camera.Render();
        camera.targetTexture = null;
    }

    static void SavePixels(string name, Color32[] pixels, int width, int height)
    {
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        image.SetPixels32(pixels);
        WritePng(name, image);
    }

    static void WritePng(string name, Texture2D image)
    {
        Directory.CreateDirectory("Logs/room-mvp-qa");
        File.WriteAllBytes("Logs/room-mvp-qa/" + name + ".png", image.EncodeToPNG());
        Object.Destroy(image);
    }
}
