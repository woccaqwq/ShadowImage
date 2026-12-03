using UnityEngine;

public class PuzzleSlot : MonoBehaviour
{
    public PieceGroup allowedGroup;
    public PuzzlePiece allowedPiece;
    [Tooltip("Optional shared type for interchangeable pieces; empty uses allowedPiece.")]
    public string allowedType;
    public PuzzlePiece Occupant { get; private set; }
    public PuzzlePiece ReservedBy { get; private set; }
    public bool Accepts(PuzzlePiece piece) => piece && (allowedGroup ? piece.group==allowedGroup : string.IsNullOrEmpty(allowedType)?piece==allowedPiece:piece.pieceType==allowedType);
    public Quaternion SnapRotation(Quaternion current)=>allowedGroup?allowedGroup.ClosestEquivalentRotation(current,transform.rotation):transform.rotation;
    public float RotationError(Quaternion current)=>Quaternion.Angle(current,SnapRotation(current));
    public bool Available(PuzzlePiece piece) => (!Occupant || Occupant==piece) && (!ReservedBy || ReservedBy==piece);
    public bool Reserve(PuzzlePiece piece) { if(!Accepts(piece)||!Available(piece)) return false; ReservedBy=piece; return true; }
    public void Commit(PuzzlePiece piece)
    {
        if(!piece || ReservedBy!=piece || !Accepts(piece) || !Available(piece)) return;
        if(piece.CurrentSlot && piece.CurrentSlot!=this) piece.CurrentSlot.Release(piece);
        ReservedBy=null; Occupant=piece; piece.CurrentSlot=this;
    }
    public void Release(PuzzlePiece piece)
    {
        if(ReservedBy==piece) ReservedBy=null;
        if(Occupant==piece) Occupant=null;
        if(piece && piece.CurrentSlot==this) piece.CurrentSlot=null;
    }
    void OnDisable() { if(Occupant) Release(Occupant); ReservedBy=null; }
}
