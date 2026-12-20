using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
public static class IsolationInstall{
 public static void Run(){
 var path="Assets/Scenes/W1_Hospital.unity";
 var old=EditorSceneManager.OpenScene(path);if(Object.FindObjectOfType<IsolationRoute>()){Debug.Log("INSTALLED");return;}
 var hero=Object.FindObjectOfType<ThirdPersonController>();
 var director=Object.FindObjectOfType<W1SimulationDirector>();
 var pickups=Object.FindObjectsOfType<W1ObjectivePickup>().OrderBy(x=>x.transform.position.z).ToArray();
 var boss=director.boss;var gate=director.roofPortal;
 var camera=Camera.main;
 Debug.Log("SOURCE "+hero+" "+boss+" "+gate+" items="+pickups.Length+" camera="+camera);
 if(!hero||!gate||!boss||pickups.Length!=5)throw new System.Exception("source");
 var scene=EditorSceneManager.OpenScene("Assets/W1Isolation/Transfer.unity",OpenSceneMode.Additive);
 SceneManager.SetActiveScene(scene);
 var tour=Object.FindObjectOfType<IsolationTour>();
 var route=new GameObject("隔离区撤离").AddComponent<IsolationRoute>();
 var nodes=route.nodes=tour.nodes;
 Object.DestroyImmediate(tour.gameObject);
 route.hero=hero;route.boss=boss;route.gate=gate;route.items=pickups;
 void Move(Transform t,Vector3 pos){
 if(t.gameObject.scene!=scene){
 if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject),PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
 t.SetParent(null,true);SceneManager.MoveGameObjectToScene(t.gameObject,scene);}
 t.position=pos;
 }
 Move(hero.transform,nodes[0].position+Vector3.up*.12f);
 if(camera&&camera.gameObject.scene!=scene)Move(camera.transform,hero.transform.position+Vector3.up*1.6f);
 Move(boss.transform,nodes[7].position);boss.minimumArenaY=-4;boss.wakeByFloorTrigger=true;
 Move(gate.transform,nodes[8].position);gate.requireActivation=false;gate.requireKey=false;gate.requireHospitalClues=true;gate.requireBossDefeat=true;gate.lowerY=-1;gate.InnerEdge=-1.3f;gate.nextSceneOverride="W2_Stronghold";
 for(int i=0;i<5;i++){
 int idx=new[]{0,1,2,4,5}[i];
 var pos=nodes[idx].position+Vector3.up*.78f;
 Move(pickups[i].transform,pos);pickups[i].goal=null;
 }
 for(int i=0;i<2;i++){
 var t=nodes[i*3+2];
 var panel=GameObject.CreatePrimitive(PrimitiveType.Cube);panel.name="隔离控制台";panel.transform.position=t.position+Vector3.up*1.27f;
 panel.transform.localScale=new Vector3(.42f,.28f,.42f);
 var c=panel.AddComponent<IsolationConsole>();c.route=route;c.from=i;
 }
 EditorSceneManager.CloseScene(old,true);
 var surface=route.gameObject.AddComponent<NavMeshSurface>();surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
 surface.BuildNavMesh();
 if(!surface.navMeshData)throw new System.Exception("navigation");
 AssetDatabase.CreateAsset(surface.navMeshData,AssetDatabase.GenerateUniqueAssetPath("Assets/W1Isolation/IsolationNav.asset"));
 for(int i=0;i<9;i++)Debug.Log("NODE "+i+" "+nodes[i].position+" nav="+NavMesh.SamplePosition(nodes[i].position,out var h,1.5f,NavMesh.AllAreas));
 if(!EditorSceneManager.SaveScene(scene,path))throw new System.Exception("save");
 AssetDatabase.SaveAssets();
 Debug.Log("INSTALLED");
 }
}