using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class PuzzleRebuildChecks
{
    static int checks;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    public static void Run()
    {
        try {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var level=UnityEngine.Object.FindObjectOfType<PuzzleLevel>();
            var rules=UnityEngine.Object.FindObjectOfType<PuzzlePlacementRules>();
            Check(level && rules,"Missing level/rules");Check(level.requiredSlots.Length==4,"Four targets");
            Check(!level.EvaluateCompletion(),"Unoccupied targets cannot complete");
            var cone=AssetDatabase.LoadAssetAtPath<PieceGroup>("Assets/PuzzleGroups/SmallCone.asset");
            var cube=AssetDatabase.LoadAssetAtPath<PieceGroup>("Assets/PuzzleGroups/SmallCube.asset");
            Check(cone.RotationError(Quaternion.Euler(0,73,0),Quaternion.identity)<.1f,"Cone axial symmetry");
            Check(cone.RotationError(Quaternion.Euler(180,0,0),Quaternion.identity)>179,"Cone inversion rejected");
            Check(cube.RotationError(Quaternion.Euler(90,90,0),Quaternion.identity)<.1f,"Cube symmetry");
            Check(cube.RotationError(Quaternion.Euler(0,45,0),Quaternion.identity)>40,"Cube wrong angle rejected");
            var pieces=UnityEngine.Object.FindObjectsOfType<PuzzlePiece>();Check(pieces.Length==4,"Four pieces");
            foreach(var start in level.startingPoses){
                var p=start.piece;p.Capture();
                Check(rules.WithinPlacementArea(p,p.transform.position,p.transform.rotation),"Target in area");
                var world=p.transform.parent.TransformPoint(start.localPosition);
                Check(rules.WithinPlacementArea(p,world,p.transform.parent.rotation*start.localRotation),"Start in area");
                Check(!rules.WithinPlacementArea(p,world+Vector3.right*10,Quaternion.identity),"Outside rejected");
            }
            var cones=Array.FindAll(pieces,p=>p.group==cone);
            var coneSlots=Array.FindAll(level.requiredSlots,s=>s.allowedGroup==cone);
            var cubePiece=Array.Find(pieces,p=>p.group==cube);var cubeSlot=Array.Find(level.requiredSlots,s=>s.allowedGroup==cube);
            Check(!cubeSlot.Accepts(cones[0]) && !coneSlots[0].Accepts(cubePiece),"Wrong groups rejected");
            foreach(var p in cones)foreach(var slot in coneSlots)Check(slot.Accepts(p),"Cone interchangeability");
            var target=cubeSlot.transform.position;var rotation=cubeSlot.transform.rotation;
            PuzzleSlot candidate;
            Check(rules.Evaluate(cubePiece,target+Vector3.right*.099f,rotation,out candidate)==PuzzlePlacementRules.Placement.Snap,"0.099m snaps");
            Check(rules.Evaluate(cubePiece,target+Vector3.right*.101f,rotation,out candidate)==PuzzlePlacementRules.Placement.Free,"0.101m free");
            for(int a=0;a<3;a++)for(int b=0;b<3;b++)if(a!=b){int c=3-a-b;var order=new[]{a,b,c};
                Check(cubeSlot.Reserve(cubePiece),"Cube reserve");cubePiece.transform.SetPositionAndRotation(target,rotation);cubeSlot.Commit(cubePiece);
                for(int i=0;i<3;i++){var p=cones[order[i]];var slot=coneSlots[i];Check(slot.Reserve(p),"Cone reserve");p.transform.SetPositionAndRotation(slot.transform.position,slot.SnapRotation(slot.transform.rotation));slot.Commit(p);}
                Check(level.EvaluateCompletion(),"Permutation completes");
                foreach(var slot in level.requiredSlots)slot.Release(slot.Occupant);
                Check(!level.EvaluateCompletion(),"Release prevents completion");
            }
            foreach(var hint in UnityEngine.Object.FindObjectsOfType<SlotPositionHint>())Check(hint.glowShader && !ShaderUtil.ShaderHasError(hint.glowShader),"Hint shader compiles");
            Directory.CreateDirectory("Artifacts/Rebuild_20261119");
            File.WriteAllText("Artifacts/Rebuild_20261119/Checks.txt","PASS: "+checks+" checks; groups, symmetry, 6 cone permutations, boundaries, snapping and shader.\n");
            Debug.Log("PUZZLE_REBUILD_CHECKS_PASS "+checks);
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
    }
}
