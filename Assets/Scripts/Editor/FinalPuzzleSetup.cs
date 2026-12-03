using UnityEngine;
using UnityEditor;

// Applied by ConceptRoomBuilder after constructing the room and interaction setup.
public static class FinalPuzzleSetup
{
    public static void Apply(PuzzleInteraction interaction)
    {
        var rules=interaction.rules;
        var oldSlots=rules.slots;
        var cube=oldSlots[0].allowedPiece;
        var cone3=oldSlots[1].allowedPiece;
        var cone2=oldSlots[2].allowedPiece;
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Whitebox/Cone.asset");
        Object.DestroyImmediate(cone3.GetComponent<Collider>());
        cone3.GetComponent<MeshFilter>().sharedMesh=mesh;
        cone3.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
        var cone1=Object.Instantiate(cone2,cone2.transform.parent);
        var slot1=new GameObject("Slot_Cone_1").AddComponent<PuzzleSlot>();
        slot1.transform.SetParent(cone2.transform.parent,false);
        var pieces=new[]{cube,cone1,cone2,cone3};
        var slots=new[]{oldSlots[0],slot1,oldSlots[2],oldSlots[1]};
        var targets=new[]{new Vector3(0,2,0),new Vector3(-.1f,2.5f,0),new Vector3(-.25f,2,0),new Vector3(.25f,2,0)};
        var starts=new[]{new Vector3(-1.55f,1.8f,0),new Vector3(1.55f,1.8f,0),new Vector3(-1.55f,2.75f,0),new Vector3(1.55f,2.75f,0)};
        var cubeGroup=AssetDatabase.LoadAssetAtPath<PieceGroup>("Assets/PuzzleGroups/SmallCube.asset");
        var coneGroup=AssetDatabase.LoadAssetAtPath<PieceGroup>("Assets/PuzzleGroups/SmallCone.asset");
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Puzzle/SlotPositionGlow.shader");
        var level=interaction.gameObject.AddComponent<PuzzleLevel>();
        level.interaction=interaction;level.requiredSlots=slots;level.startingPoses=new PuzzleLevel.StartingPose[4];
        for(int i=0;i<4;i++) {
            var piece=pieces[i];var slot=slots[i];
            piece.name=i==0?"Puzzle_Cube":"Cone_"+i;
            piece.pieceType=i==0?"Puzzle_Cube":"Puzzle_Cone";
            piece.group=i==0?cubeGroup:coneGroup;
            piece.transform.localPosition=targets[i];piece.transform.localRotation=Quaternion.Euler(0,0,i==0?0:i==1?90:180);
            piece.transform.localScale=Vector3.one*.5f;
            slot.name="Slot_"+piece.name;slot.allowedPiece=piece;slot.allowedGroup=piece.group;
            slot.transform.SetPositionAndRotation(piece.transform.position,piece.transform.rotation);
            slot.gameObject.AddComponent<SlotPositionHint>().glowShader=shader;
            level.startingPoses[i]=new PuzzleLevel.StartingPose {piece=piece,localPosition=starts[i],localRotation=Quaternion.identity};
        }
        rules.slots=slots;rules.positionTolerance=.1f;rules.angleTolerance=15;
        rules.frameHalfSize=new Vector2(.9f,.75f);rules.placementAreaSize=new Vector3(5,3,1.5f);
        interaction.GetComponent<InteractionHUD>().level=level;
        foreach(var t in cube.transform.parent.GetComponentsInChildren<Transform>()) {
            if(t.name=="FloatingFrame_Vertical") {
                t.position=new Vector3(Mathf.Sign(t.position.x)*.94f,2.3f,0);t.localScale=new Vector3(.08f,1.66f,.08f);
            } else if(t.name=="FloatingFrame_Horizontal") {
                t.position=new Vector3(0,t.position.y<2.3f?1.51f:3.09f,0);t.localScale=new Vector3(1.8f,.08f,.08f);
            } else continue;
            t.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
