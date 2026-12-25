using UnityEngine;
using UnityEditor;
using MedusaHorror.Player;
using MedusaHorror.Gameplay;
using System.Linq;
public static class StationWalk
{
 public static void Run(){
 var pc=Object.FindObjectOfType<ThirdPersonController>();
 var cc=pc.GetComponent<CharacterController>();
 Physics.SyncTransforms();
 var origin=pc.transform.position;
 // 沿站台外侧绕开东侧柱列，不能从 (14.5,-2) 斜切到登车点
 var points=new Vector3[]{
 new(-5.4f,0,-.8f),new(-5,0,-13),new(-3.25f,0,-14),new(-5,0,-15.4f),
 new(-5,0,-18),new(-3.25f,0,-18),new(-5,0,-18),new(-5,0,-25),new(-5,4,-34),
 new(14.5f,4,-34),new(14.5f,0,-24),new(14.5f,0,-18.8f),new(14.5f,0,-13),
 new(14.5f,0,-8),new(12.6f,0,-8),new(14.5f,0,-8),new(14.5f,0,-5),
 new(14.5f,0,-3),new(12.6f,0,-3),new(14.5f,0,-3),
 new(14.4f,0,.65f),new(12.65f,0,.65f),new(11.4f,0,.05f)};
 foreach(var dest in points.Concat(points.Reverse()).Append(origin)){
 int n=0;
 for(;n<720;n++){
 var d=Vector3.ProjectOnPlane(dest-pc.transform.position,Vector3.up);
 if(d.magnitude<.12f)break;
 cc.Move(d.normalized*.067f-Vector3.up*.055f);}
 var reached=n<720 && Mathf.Abs(dest.y-pc.transform.position.y)<.6f && Vector3.ProjectOnPlane(dest-pc.transform.position,Vector3.up).magnitude<.2f;
 Debug.Log("WALK "+dest+" "+pc.transform.position+" steps "+n+" reached="+reached);
 if(!reached){
   var hits=Physics.CapsuleCastAll(pc.transform.position+Vector3.up*.15f,pc.transform.position+Vector3.up*1.55f,.28f,(dest-pc.transform.position).normalized,.8f,~0,QueryTriggerInteraction.Ignore);
   foreach(var h in hits) if(!h.transform.IsChildOf(pc.transform)) Debug.LogError("WALK_BLOCK "+h.collider.name+" at "+h.point);
   EditorApplication.Exit(1); return;
 }
 }
 UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");
 MedusaHorror.EditorTools.W3ExperienceValidation.Start();
 }
}
