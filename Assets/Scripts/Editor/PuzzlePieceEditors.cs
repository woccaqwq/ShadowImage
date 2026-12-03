using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(PieceGroup)), CanEditMultipleObjects]
sealed class PieceGroupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("description"));
        var shape = serializedObject.FindProperty("shape");
        EditorGUILayout.PropertyField(shape, new GUIContent("Shape"));

        if (shape.hasMultipleDifferentValues)
        {
            EditorGUILayout.HelpBox("Select a common shape to edit its dimensions.", MessageType.Info);
        }
        else
        {
            switch ((PieceGroup.ShapeType)shape.intValue)
            {
                case PieceGroup.ShapeType.Legacy:
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("symmetryType"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("localSymmetryAxis"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("equivalentEulerAngles"));
                    break;
                case PieceGroup.ShapeType.Cylinder:
                    Dimension("diameter", "Diameter (m)");
                    Dimension("height", "Height (m)");
                    break;
                case PieceGroup.ShapeType.Cone:
                    Dimension("diameter", "Base Diameter (m)");
                    Dimension("height", "Height (m)");
                    break;
                case PieceGroup.ShapeType.Cube:
                    Dimension("sideLength", "Side Length (m)");
                    break;
                case PieceGroup.ShapeType.Sphere:
                    Dimension("diameter", "Diameter (m)");
                    break;
                case PieceGroup.ShapeType.Cuboid:
                    Dimension("width", "Width X (m)");
                    Dimension("height", "Height Y (m)");
                    Dimension("depth", "Depth Z (m)");
                    break;
            }
        }

        if (serializedObject.ApplyModifiedProperties()) PuzzlePiecePreview.QueueRefresh();
    }

    void Dimension(string field, string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(field), new GUIContent(label));
}

[CustomEditor(typeof(PuzzlePiece)), CanEditMultipleObjects]
sealed class PuzzlePieceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("group"));
        var shape = serializedObject.FindProperty("baseShape");
        if (!shape.hasMultipleDifferentValues && shape.intValue == (int)PieceGroup.ShapeType.Legacy)
            EditorGUILayout.PropertyField(serializedObject.FindProperty("pieceType"));
        if (serializedObject.ApplyModifiedProperties()) PuzzlePiecePreview.QueueRefresh();

        if (!shape.hasMultipleDifferentValues && shape.intValue != (int)PieceGroup.ShapeType.Legacy)
            EditorGUILayout.LabelField("Base Shape", ((PieceGroup.ShapeType)shape.intValue).ToString());

        foreach (PuzzlePiece piece in targets)
        {
            var issue = piece.SpecificationIssue;
            if (issue != null)
                EditorGUILayout.HelpBox($"{piece.name}: {issue}", MessageType.Warning);
            else if (piece.group && piece.BaseShape != PieceGroup.ShapeType.Legacy &&
                     piece.group.TryGetDimensions(out _) && !Application.IsPlaying(piece.gameObject) &&
                     piece.transform.lossyScale != Vector3.one)
                EditorGUILayout.HelpBox("Use unit scale on the piece root and its parents for dimensions in world meters.", MessageType.Warning);
        }
    }
}

[CustomEditor(typeof(PuzzleSlot)), CanEditMultipleObjects]
sealed class PuzzleSlotEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedGroup"));

        // Keep existing legacy bindings editable. New slots use the group field alone.
        bool legacySelection = true;
        foreach (PuzzleSlot slot in targets)
        {
            if (!slot.allowedPiece && string.IsNullOrEmpty(slot.allowedType) &&
                !(slot.allowedGroup && slot.allowedGroup.Shape == PieceGroup.ShapeType.Legacy))
            {
                legacySelection = false;
                break;
            }
        }
        if (legacySelection)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedPiece"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedType"));
        }
        serializedObject.ApplyModifiedProperties();
    }
}

[InitializeOnLoad]
static class PuzzlePiecePreview
{
    static PuzzlePiecePreview()
    {
        EditorApplication.hierarchyChanged += QueueRefresh;
        EditorApplication.projectChanged += QueueRefresh;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) QueueRefresh();
        };
        EditorSceneManager.sceneOpened += (_, __) => QueueRefresh();
        PrefabStage.prefabStageOpened += _ => QueueRefresh();
        Undo.undoRedoPerformed += QueueRefresh;
        QueueRefresh();
    }

    internal static void QueueRefresh()
    {
        EditorApplication.delayCall -= Refresh;
        EditorApplication.delayCall += Refresh;
    }

    static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var piece in Resources.FindObjectsOfTypeAll<PuzzlePiece>())
        {
            if (piece.BaseShape != PieceGroup.ShapeType.Legacy && !EditorUtility.IsPersistent(piece) &&
                piece.gameObject.scene.IsValid() && piece.gameObject.scene.isLoaded)
                piece.RefreshGeometry();
        }
    }
}
