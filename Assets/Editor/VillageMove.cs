using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
using System.Linq;
using System.IO;
public static class VillageMove{
 const string path="Assets/Scenes/W2_Stronghold.unity";

 static Vector3 V(float x,float z)=>new Vector3(x,0,z);
 static readonly Vector3 offset=Vector3.right*250;
 static float Distance(Vector3 p){
 float best=9999;var line=VillageTrail.Line;
 for(int i=3;i<line.Length-1;i++){
 var d=line[i+1]-line[i];
 best=Mathf.Min(best,(p-line[i]-d*Mathf.Clamp01(Vector3.Dot(p-line[i],d)/d.sqrMagnitude)).magnitude);}
 return best;
 }
 static bool Clear(Vector3 p)=>Distance(p)<6 || (p.x>1396&&p.x<1513&&p.z>998&&p.z<1301);
 static void NormalizeInteractivePoints(){
  foreach(var npc in Object.FindObjectsOfType<NpcQuestGiver>()){
   if(npc.name=="旧村记录员 · 小禾") npc.transform.position=new Vector3(1459,104,1228);
   if(npc.name=="旧村联络员 · 周叔") npc.transform.position=new Vector3(1454,104,1220);
  }
  foreach(var q in Object.FindObjectsOfType<W2QuestSite>()){
   if(q.questId=="w2_village_record") q.transform.position=new Vector3(1432,105.6f,1048);
   if(q.questId=="w2_village_radio") q.transform.position=new Vector3(1453,105.6f,1264);
   if(q.questId=="w2_medic" && q.transform.position.x>1350) q.transform.position=new Vector3(1462,104,1226);
  }
  foreach(var point in Object.FindObjectsOfType<FortressRecoveryPoint>())
   if(point.name=="传送组件回收点2")point.transform.position=new Vector3(1436,105.6f,1048);
 }
 static void Grade(Terrain terrain){
 var t=terrain.terrainData;int n=t.heightmapResolution;float cell=t.size.x/(n-1);
 var old=t.GetHeights(0,0,n,n);var h=(float[,])old.Clone();
 for(int j=490;j<685;j++)for(int i=580;i<800;i++){
 float x=i*cell,z=j*cell;
 float r=Mathf.Max(1398-x,x-1510,998-z,z-1300);
 float d=Distance(V(x,z));
 float target=Mathf.Lerp(105.6f,104,Mathf.InverseLerp(1166,1370,x));
 float y=Mathf.Lerp(old[j,i]*300,target,1-Mathf.SmoothStep(0,1,(d-6)/18));
 if(r<22){
 float local=old[j,i-128]*300;
 if(z>1280)local=Mathf.Lerp(local,104,1-Mathf.SmoothStep(0,1,(d-5)/10));
 y=Mathf.Lerp(y,local,1-Mathf.SmoothStep(0,1,r/22));}
 h[j,i]=y/300;}
 t.SetHeights(0,0,h);
 t.SetTreeInstances(t.treeInstances.Where(q=>!Clear(V(q.position.x*2000,q.position.z*2000))).ToArray(),true);
 float ds=2000f/t.detailResolution;
 int x0=(int)(1132/ds),z0=(int)(990/ds),w=(int)(390/ds),l=(int)(320/ds);
 for(int k=0;k<t.detailPrototypes.Length;k++){
 var a=t.GetDetailLayer(x0,z0,w,l,k);
 for(int j=0;j<l;j++)for(int i=0;i<w;i++)if(Clear(V((i+x0)*ds,(j+z0)*ds)))a[j,i]=0;
 t.SetDetailLayer(x0,z0,k,a);}
 terrain.Flush();EditorUtility.SetDirty(t);
 var nature=GameObject.Find("NatureEnvironment").transform;
 var zone=new Bounds(new Vector3(1454,105,1149),new Vector3(120,21,306));
 var east=new Bounds(new Vector3(1176,109,1088),new Vector3(7,22,140));
 foreach(var r in nature.GetComponentsInChildren<MeshRenderer>()){
 var b=r.bounds;var p=b.center;p.y=0;
 if(!b.Intersects(east)&&!zone.Intersects(b)&&Distance(p)>5+b.extents.magnitude)continue;
 var a=r.GetComponentInParent<LODGroup>();var tr=a?a.transform:r.transform;
 if(tr!=nature&&tr.GetComponentsInChildren<MeshRenderer>().Length<16)tr.gameObject.SetActive(false);}
 }
 public static void Run(){
 var sc=EditorSceneManager.OpenScene(path);
 var urban=GameObject.Find("UrbanEnvironment").transform;
 bool migrate=urban.position.x<1300;
 var land=Object.FindObjectOfType<Terrain>();var surface=Object.FindObjectOfType<NavMeshSurface>();var saved=surface.navMeshData;
 var dir="../VillageBackup"+System.DateTime.Now.ToString("yyyyMMddHHmmss");Directory.CreateDirectory(dir);
 foreach(string p in new[]{path,AssetDatabase.GetAssetPath(land.terrainData),AssetDatabase.GetAssetPath(saved),"Assets/Art/RealisticFortress/FortressVillageRoad.asset"})File.Copy(p,dir+"/"+Path.GetFileName(p));
 Debug.Log("BACKUP "+dir);
 if(migrate){ SiegeSceneAudit.Render("餐馆迁移前",new Vector3(1176,109,1024),new Vector3(1176,108,1041));
 urban.Find("Vehicles").gameObject.SetActive(false);
 foreach(var g in sc.GetRootGameObjects())if(g.name=="UrbanEnvironment"||g.name=="VillageResidents"||g.name.StartsWith("StreetFire_"))g.transform.position+=offset;
 foreach(var p in Object.FindObjectsOfType<ReflectionProbe>())if(p.transform.position.x>1150&&p.transform.position.x<1300)p.transform.position+=offset;
 foreach(Transform child in GameObject.Find("SiegeCampaignServices").transform)
 if(child.GetComponent<FortressRecoveryPoint>()||child.name=="村庄补给商人")child.position+=offset;
 Grade(land);W2ConnectedWorldSetup.BuildRoad(land);
 surface.center=new Vector3(1255,120,1135);surface.size=new Vector3(596,100,394); }
 Physics.SyncTransforms();
 NormalizeInteractivePoints(); Physics.SyncTransforms();
 var doors=Object.FindObjectsOfType<DoorInteractable>();var qs=doors.Select(d=>d.transform.rotation).ToArray();
 foreach(var d in doors)d.transform.rotation*=Quaternion.Euler(0,d.openAngle,0);
 var gate=Object.FindObjectsOfType<WardService>().First(a=>a.shutter).gameObject;gate.SetActive(false);
 Physics.SyncTransforms();surface.BuildNavMesh();surface.RemoveData();EditorUtility.CopySerialized(surface.navMeshData,saved);surface.navMeshData=saved;surface.AddData();EditorUtility.SetDirty(saved);
 for(int i=0;i<doors.Length;i++)doors[i].transform.rotation=qs[i];gate.SetActive(true);Physics.SyncTransforms();

 if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("save");
 AssetDatabase.SaveAssets();Verify();
 }
 public static void Verify(){ EditorSceneManager.OpenScene(path); Physics.SyncTransforms(); bool passed=true;

 var hero=Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
 var cc=hero.GetComponent<CharacterController>();var orig=hero.transform.position;
 var road=VillageTrail.Line;
 var start=new Vector3(1146,106,1166);
 cc.enabled=false;hero.transform.position=start;cc.enabled=true;Physics.SyncTransforms();
 for(int j=3;j<road.Length-1;j++){
 var delta=road[j+1]-road[j];int count=Mathf.CeilToInt(delta.magnitude/.1f);
 for(int k=0;k<count;k++)cc.Move(delta/count+Vector3.down*.07f);
 passed &= Vector3.Distance(V(hero.transform.position.x,hero.transform.position.z),road[j+1])<0.4f; Debug.Log("VWALK "+road[j+1]+" got "+hero.transform.position);}
 cc.enabled=false;hero.transform.position=orig;cc.enabled=true;Physics.SyncTransforms();
 UnityEngine.AI.NavMesh.SamplePosition(orig,out var from,5,-1);
 var targets=Object.FindObjectsOfType<Transform>().Where(t=>t.position.x>1350&&(t.GetComponent<FortressRecoveryPoint>()||t.GetComponent<W2QuestSite>()||t.GetComponent<SurvivalMerchant>()||t.GetComponent<NpcQuestGiver>())).ToArray();
 passed &= targets.Length==10 && !GameObject.Find("UrbanEnvironment").transform.Find("Vehicles").gameObject.activeSelf;
 foreach(var t in targets.Append(null)){
 var dest=t?t.position:VillageTrail.Safe;
 var p=new UnityEngine.AI.NavMeshPath();
 bool ok=UnityEngine.AI.NavMesh.SamplePosition(dest,out var end,2,-1)&&UnityEngine.AI.NavMesh.CalculatePath(from.position,end.position,-1,p);
 passed &= ok && p.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
 Debug.Log("VPATH "+(t?t.name:"安全点")+" "+dest+" "+ok+" "+p.status+" "+p.corners.LastOrDefault());}
 SiegeSceneAudit.Render("餐馆迁移后",new Vector3(1426,109,1024),new Vector3(1426,108,1041));
 SiegeSceneAudit.Render("村庄远景",new Vector3(1177,124,1156),new Vector3(1390,104,1220));
 RealisticFortressIntegration.Shot("村庄间距.png",new Vector3(1260,520,1150),new Vector3(1260,105,1150),true,205); if(!passed)throw new System.Exception("村庄复测未通过");
 }
}
