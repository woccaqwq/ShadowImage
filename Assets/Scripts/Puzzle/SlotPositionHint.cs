using UnityEngine;
using UnityEngine.Rendering;
[RequireComponent(typeof(PuzzleSlot))]
public class SlotPositionHint : MonoBehaviour {
 public Shader glowShader;
 [Min(.01f)] public float diameter=.16f;
 public Color glowColor=new Color(1,.65f,.15f,1);
 [Range(0,1)] public float pulseAmount=.55f;
 [Range(0,.5f)] public float pulseScaleAmount=.15f;
 [Min(0)] public float pulseFrequency=.5f;
 PuzzleSlot slot;Camera viewer;GameObject visual;Mesh mesh;Material material;MeshRenderer rendererHint;
 void Start(){
  slot=GetComponent<PuzzleSlot>();viewer=Camera.main;
  if(!glowShader){enabled=false;return;}
  visual=new GameObject("PositionHint");visual.layer=2;visual.transform.SetParent(transform,false);
  mesh=new Mesh {name="SlotHintQuad"};
  mesh.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
  mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();
  visual.AddComponent<MeshFilter>().sharedMesh=mesh;material=new Material(glowShader);
  rendererHint=visual.AddComponent<MeshRenderer>();rendererHint.sharedMaterial=material;
  rendererHint.shadowCastingMode=ShadowCastingMode.Off;rendererHint.receiveShadows=false;
  rendererHint.lightProbeUsage=LightProbeUsage.Off;rendererHint.reflectionProbeUsage=ReflectionProbeUsage.Off;
 }
 void LateUpdate(){
  if(!visual)return;rendererHint.enabled=slot && slot.isActiveAndEnabled && !slot.Occupant;if(!rendererHint.enabled)return;
  if(!viewer)viewer=Camera.main;if(viewer)visual.transform.rotation=viewer.transform.rotation;
  float wave=pulseFrequency>0?(Mathf.Sin(Time.time*Mathf.PI*2*pulseFrequency)+1)*.5f:1;
  float size=pulseFrequency>0?Mathf.Lerp(1-pulseScaleAmount,1+pulseScaleAmount,wave):1;
  visual.transform.localScale=Vector3.one*Mathf.Max(.01f,diameter)*size;
  var color=glowColor;color.a*=Mathf.Lerp(1-Mathf.Clamp01(pulseAmount),1,wave);material.SetColor("_Color",color);
 }
 void OnDisable(){if(rendererHint)rendererHint.enabled=false;}
 void OnDestroy(){if(visual)Destroy(visual);if(mesh)Destroy(mesh);if(material)Destroy(material);}
}
