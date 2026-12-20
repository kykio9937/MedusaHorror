using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using MedusaHorror.Gameplay;
using System.Linq;
public static class CastCheck{
 public static void Run(){
 var sc=EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");
 var village=Object.FindObjectsOfType<SurvivalMerchant>().Single(x=>x.name.Contains("村庄"));
 var old=village.transform.Find("StoryCast_Omar_02");
 string FileFor(string name)=>AssetDatabase.GetAllAssetPaths().First(x=>x.EndsWith("/"+name));
 if(old){
 var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FileFor("Sci_Fi_Character_06_03.prefab")),village.transform,false);
 model.name="StoryCast_Sci_Fi_Character_06_03";
 model.transform.localPosition=Vector3.zero;
 model.transform.localRotation=Quaternion.identity;
 var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
 var b=skins.First().bounds;foreach(var s in skins)b.Encapsulate(s.bounds);
 model.transform.localScale*=1.69f/b.size.y;
 model.transform.position+=Vector3.up*(village.transform.position.y-skins.Min(s=>s.bounds.min.y));
 foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
 model.GetComponentInChildren<Animator>().runtimeAnimatorController=old.GetComponentInChildren<Animator>().runtimeAnimatorController;
 Object.DestroyImmediate(old.gameObject);
 }
 var idle=AssetDatabase.LoadAllAssetsAtPath(FileFor("Defender@Idle_01.FBX")).OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));
 foreach(var t in Object.FindObjectsOfType<Transform>().Where(x=>x.name.StartsWith("StoryCast_"))){
 var a=t.GetComponentInChildren<Animator>();
 if(a&&!a.runtimeAnimatorController){
 var ac=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath("Assets/StoryCast/Post.controller"));
 ac.layers[0].stateMachine.AddState("Stand").motion=idle;
 a.runtimeAnimatorController=ac;
 }
 }
 AssetDatabase.SaveAssets();
 if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("save");
 var used=new System.Collections.Generic.HashSet<string>();
 foreach(var scenePath in System.IO.Directory.GetFiles("Assets/Scenes","W*.unity")){
 var area=EditorSceneManager.OpenScene(scenePath.Replace('\\','/'));
 foreach(var t in Object.FindObjectsOfType<Transform>().Where(x=>x.name.StartsWith("StoryCast_"))){
 var a=t.GetComponentInChildren<Animator>();
 var skins=t.GetComponentsInChildren<SkinnedMeshRenderer>();
 Debug.Log("VERIFY "+area.name+" "+t.parent.name+" "+t.name+" unique="+used.Add(t.name)+" controller="+(a&&a.runtimeAnimatorController)+" valid="+skins.All(s=>s.sharedMesh&&s.sharedMaterials.All(m=>m&&m.shader&&!m.shader.name.Contains("Error"))));
 }
 }
 }
}
