using UnityEngine;

public class PuzzlePlacementRules : MonoBehaviour
{
    public Transform operationPlane;
    public Light puzzleLight;
    public Vector2 frameHalfSize=new Vector2(2,1.25f);
    public Vector3 placementAreaSize=new Vector3(5,3,1.5f);
    public float positionTolerance=.1f, angleTolerance=15;
    public PuzzleSlot[] slots;
    public enum Placement { Outside, Free, Snap }
    public bool Ready => operationPlane;
    public bool PlanePoint(Ray ray,float reach,out Vector3 point)
    {
        point=default;
        if(!Ready) return false;
        if(new Plane(operationPlane.forward,operationPlane.position).Raycast(ray,out float d) && d<=reach) { point=ray.GetPoint(d); return true; }
        return false;
    }
    public Placement Evaluate(PuzzlePiece piece,Vector3 position,Quaternion rotation,out PuzzleSlot candidate)
    {
        candidate=null;
        if(!WithinPlacementArea(piece,position,rotation)) return Placement.Outside;
        float best=float.PositiveInfinity;
        if(slots!=null) foreach(var slot in slots)
        {
            if(!slot || !slot.isActiveAndEnabled || !slot.Accepts(piece)||!slot.Available(piece)) continue;
            if(!WithinPlacementArea(piece,slot.transform.position,slot.SnapRotation(rotation))) continue;
            float distance=Vector3.ProjectOnPlane(position-slot.transform.position,operationPlane.forward).magnitude;
            if(distance<=positionTolerance && slot.RotationError(rotation)<=angleTolerance && distance<best)
            { best=distance; candidate=slot; }
        }
        return candidate?Placement.Snap:Placement.Free;
    }
    public bool WithinPlacementArea(PuzzlePiece piece,Vector3 position,Quaternion rotation)
    {
        if(!Ready || !piece || piece.LocalVertices==null || piece.LocalVertices.Length==0) return false;
        if(placementAreaSize.x<=0 || placementAreaSize.y<=0 || placementAreaSize.z<=0)return false;
        var matrix=piece.DestinationMatrix(position,rotation);var half=placementAreaSize*.5f;
        foreach(var vertex in piece.LocalVertices){
            var offset=matrix.MultiplyPoint3x4(vertex)-operationPlane.position;
            if(Mathf.Abs(Vector3.Dot(offset,operationPlane.right))>half.x+.0001f || Mathf.Abs(Vector3.Dot(offset,operationPlane.up))>half.y+.0001f || Mathf.Abs(Vector3.Dot(offset,operationPlane.forward))>half.z+.0001f)return false;
        }
        return true;
    }
    void OnDrawGizmosSelected(){
        if(!operationPlane)return;var old=Gizmos.matrix;
        Gizmos.matrix=Matrix4x4.TRS(operationPlane.position,operationPlane.rotation,Vector3.one);
        Gizmos.color=Color.cyan;Gizmos.DrawWireCube(Vector3.zero,placementAreaSize);Gizmos.matrix=old;
    }
}
