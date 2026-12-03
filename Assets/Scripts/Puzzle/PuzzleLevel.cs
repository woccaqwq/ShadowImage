using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
public class PuzzleLevel : MonoBehaviour
{
    [Serializable] public class StartingPose { public PuzzlePiece piece; public Vector3 localPosition; public Quaternion localRotation=Quaternion.identity; }
    public StartingPose[] startingPoses;
    public PuzzleSlot[] requiredSlots;
    public PuzzleInteraction interaction;
    [Min(0)] public float completionDelay=.3f;
    public UnityEvent onCompleted=new UnityEvent();
    public bool IsComplete {get;private set;}
    public int SolvedCount {get;private set;}
    float stableTime;
    readonly HashSet<PuzzlePiece> pieces=new HashSet<PuzzlePiece>();
    readonly HashSet<PuzzleSlot> slots=new HashSet<PuzzleSlot>();
    void Awake() {
        if(startingPoses==null)return;
        foreach(var p in startingPoses) if(p!=null && p.piece) {
            if(p.piece.CurrentSlot)p.piece.CurrentSlot.Release(p.piece);
            p.piece.transform.localPosition=p.localPosition;p.piece.transform.localRotation=p.localRotation;
        }
    }
    public bool EvaluateCompletion() {
        SolvedCount=0;pieces.Clear();slots.Clear();
        if(requiredSlots==null || requiredSlots.Length==0)return false;
        foreach(var s in requiredSlots) {
            if(!s || !s.isActiveAndEnabled || !slots.Add(s))continue;
            var p=s.Occupant;
            if(!p || !p.isActiveAndEnabled || p.CurrentSlot!=s || !s.Accepts(p))continue;
            if(Vector3.Distance(p.transform.position,s.transform.position)>.005f || s.RotationError(p.transform.rotation)>.1f)continue;
            if(pieces.Add(p))SolvedCount++;
        }
        return SolvedCount==requiredSlots.Length && interaction && !interaction.IsManipulating;
    }
    void LateUpdate() {
        if(IsComplete)return;
        if(!EvaluateCompletion()){stableTime=0;return;}
        stableTime+=Time.deltaTime;
        if(stableTime<Mathf.Max(0,completionDelay))return;
        IsComplete=true;onCompleted.Invoke();
    }
}
