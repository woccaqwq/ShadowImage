using System.Collections.Generic;
using UnityEngine;

public class PuzzlePiece : MonoBehaviour
{
    public PieceGroup group;
    public string pieceType;
    [SerializeField, HideInInspector] PieceGroup.ShapeType baseShape;
    [SerializeField, HideInInspector] MeshFilter geometry;

    public PuzzleSlot CurrentSlot { get; internal set; }
    public Vector3 SavedPosition { get; private set; }
    public Quaternion SavedRotation { get; private set; }
    public Vector3 OriginalScale { get; private set; }
    public Vector3[] LocalVertices { get; private set; }
    Collider[] colliders;
    bool[] colliderStates;

    public PieceGroup.ShapeType BaseShape => baseShape;

    public string SpecificationIssue
    {
        get
        {
            if (!group || group.Shape == PieceGroup.ShapeType.Legacy) return null;
            if (baseShape != group.Shape)
                return $"'{group.name}' specifies {group.Shape}. Choose the {group.Shape} base prefab (current: {baseShape}).";
            if (!geometry || geometry.transform.parent != transform || !geometry.sharedMesh)
                return "The base prefab needs a Geometry child with a source mesh.";
            if (!group.TryGetDimensions(out _)) return "Specification dimensions must be positive and finite.";
            return null;
        }
    }

    void Awake()
    {
        var issue = SpecificationIssue;
        if (issue != null) Debug.LogError(issue, this);
        RefreshGeometry();
    }

    /// <summary>Updates the child geometry after a specification is assigned or changed.</summary>
    public void RefreshGeometry()
    {
        if (baseShape == PieceGroup.ShapeType.Legacy || !geometry ||
            geometry.transform.parent != transform || !geometry.sharedMesh) return;

        var bounds = geometry.sharedMesh.bounds;
        var size = bounds.size;
        var scale = Vector3.one;
        if (group && group.Shape == baseShape && group.TryGetDimensions(out var dimensions))
        {
            if (size.x <= 0f || size.y <= 0f || size.z <= 0f) return;
            scale = new Vector3(dimensions.x / size.x, dimensions.y / size.y, dimensions.z / size.z);
        }

        // Derive size and pivot from the source mesh. Interaction owns the root transform.
        var child = geometry.transform;
        var offset = -Vector3.Scale(bounds.center, scale);
        if (!child.localScale.Equals(scale)) child.localScale = scale;
        if (!child.localPosition.Equals(offset)) child.localPosition = offset;
    }

    public void Capture()
    {
        SavedPosition=transform.position; SavedRotation=transform.rotation; OriginalScale=transform.localScale;
        // Cache root-local geometry before presentation changes size or position.
        var points=new List<Vector3>();
        foreach(var filter in GetComponentsInChildren<MeshFilter>())
        {
            if(!filter.sharedMesh || !filter.sharedMesh.isReadable) { LocalVertices=null; return; }
            var matrix=transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            foreach(var v in filter.sharedMesh.vertices) points.Add(matrix.MultiplyPoint3x4(v));
        }
        LocalVertices=points.ToArray();
    }
    public void DisableCollision()
    {
        colliders=GetComponentsInChildren<Collider>(); colliderStates=new bool[colliders.Length];
        for(int i=0;i<colliders.Length;i++) { colliderStates[i]=colliders[i].enabled; colliders[i].enabled=false; }
    }
    public void RestoreCollision()
    {
        if(colliders!=null) for(int i=0;i<colliders.Length;i++) if(colliders[i]) colliders[i].enabled=colliderStates[i];
        colliders=null;
    }
    public void RestorePose() { transform.SetPositionAndRotation(SavedPosition,SavedRotation); transform.localScale=OriginalScale; }
    public Matrix4x4 DestinationMatrix(Vector3 position,Quaternion rotation)
    {
        var parent=transform.parent;
        return parent ? parent.localToWorldMatrix*Matrix4x4.TRS(parent.InverseTransformPoint(position),Quaternion.Inverse(parent.rotation)*rotation,OriginalScale)
            : Matrix4x4.TRS(position,rotation,OriginalScale);
    }
}
