using UnityEngine;
using MedusaHorror.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using System.Linq;
using System.IO;
public static class CastSetup {
 static string Find(string end)=>AssetDatabase.GetAllAssetPaths().First(p=>p.EndsWith("/"+end,System.StringComparison.OrdinalIgnoreCase)&&p.StartsWith("Assets/"));
 static AnimationClip Clip(string file)=>AssetDatabase.LoadAllAssetsAtPath(Find(file)).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
 static UnityEditor.Animations.AnimatorController controller;
 static void BossController(){
 controller=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath("Assets/StoryCast/Specimen.controller"));
 var sm=controller.layers[0].stateMachine;
 foreach(var key in new[]{"Idle","Walk","Attack","Scream","Death","Run"}){
 var clip=Clip("Alien_14@"+key+".fbx");
 var s=sm.AddState(key);s.motion=clip;
 Debug.Log("CLIP "+key+" "+clip.length);
 if(key=="Idle")sm.defaultState=s;
 }
 }
 static void Dress(Component root,string file,float height,bool boss=false){
 // 保留已按剧情单独选定的角色，避免重跑旧工具时覆盖或叠加 Omar。
 if(root.transform.Cast<Transform>().Any(t=>t.name.StartsWith("StoryCast_",System.StringComparison.Ordinal)))return;
 var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Find(file+".prefab"));
 var old=root.GetComponentsInChildren<Renderer>(true);
 var anim=root.GetComponentInChildren<Animator>(true);
 var idle=anim?anim.runtimeAnimatorController:null;
 var g=Object.Instantiate(prefab,root.transform,false);
 g.name="StoryCast_"+file;
 g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;
 var skins=g.GetComponentsInChildren<SkinnedMeshRenderer>();
 if(skins.Length==0||skins.Any(s=>!s.sharedMesh||s.sharedMaterials.Any(m=>!m||!m.shader||m.shader.name.Contains("Error")))){
 Debug.LogError("INVALID "+file);Object.DestroyImmediate(g);return;}
 var b=skins[0].bounds;foreach(var s in skins)b.Encapsulate(s.bounds);
 if(b.size.y<.05f){Debug.LogError("BAD SIZE "+file);Object.DestroyImmediate(g);return;}
 g.transform.localScale*=height/b.size.y;
 g.transform.position+=Vector3.up*(root.transform.position.y-skins.Min(s=>s.bounds.min.y));
 foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=false;
 foreach(var r in old)if(r is MeshRenderer||r is SkinnedMeshRenderer)r.enabled=false;
 foreach(var v in root.GetComponentsInChildren<NpcVariation>(true))v.enabled=false;
 foreach(var v in root.GetComponentsInChildren<CreatureAnimation>(true))v.enabled=false;
 var a=g.GetComponentInChildren<Animator>();
 if(!a)a=g.AddComponent<Animator>();
 a.applyRootMotion=false;
 if(boss){
 a.runtimeAnimatorController=controller;
 var drive=g.AddComponent<SpecimenMotion>();drive.actor=a;drive.boss=(MedusaBoss)root;
 }else if(a.isHuman){
 if(idle&&anim.isHuman)a.runtimeAnimatorController=idle;
 else{
 var pose=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath("Assets/StoryCast/Stand.controller"));
 pose.layers[0].stateMachine.AddState("Stand").motion=Clip("Defender@Idle_01.FBX");a.runtimeAnimatorController=pose;
 }}
 Debug.Log("CAST "+root.name+" "+file+" skins="+skins.Length+" human="+a.isHuman+" controller="+a.runtimeAnimatorController);
 }
 public static void Run(){
 BossController();
 foreach(var path in Directory.GetFiles("Assets/Scenes","W*.unity")){
 var sc=EditorSceneManager.OpenScene(path.Replace('\\','/'));
 Debug.Log("AREA "+sc.name+" NPC="+Object.FindObjectsOfType<NpcQuestGiver>().Length+" variants="+Object.FindObjectsOfType<NpcVariation>().Length);
 bool changed=false;
 if(sc.name=="W1_Hospital"){Dress(Object.FindObjectOfType<IsolationRoute>().boss,"Alien_14",2.08f,true);changed=true;}
 foreach(var c in Object.FindObjectsOfType<GuardCaptain>()){c.preserveScenePlacement=true;Dress(c,"Sci_Fi_Guard_01",1.91f);changed=true;}
 foreach(var n in Object.FindObjectsOfType<NpcQuestGiver>()){
 string file=null;
 switch(n.def.id){
 case "w2_medic":file="Sci_Fi_Character_07_01";break;
 case "w2_supply":file="Defender_01";break;
 case "w2_watch":file="Sci_Fi_09_Character_01";break;
 case "w2_village_record":file="Sci_Fi_Character_06_01";break;
 case "w2_village_radio":file="Omar_01";break;
 case "w4_home_light":file="Sci_Fi_Character_07_02";break;}
 if(file!=null){Dress(n,file,n.def.id=="w2_village_record"?1.64f:1.76f);changed=true;}
 }
 foreach(var m in Object.FindObjectsOfType<SurvivalMerchant>()){if(!m.GetComponent<NpcQuestGiver>()){Dress(m,"Omar_02",1.82f);changed=true;}}
 if(changed&&!EditorSceneManager.SaveScene(sc))throw new System.Exception("save "+path);
 }
 AssetDatabase.SaveAssets();
 Debug.Log("CAST DONE");
 }
}
