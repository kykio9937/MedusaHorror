using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
using System.Linq;
using System.IO;
public static class FortressExpansion{
 const string path="Assets/Scenes/W2_Stronghold.unity";
 static Transform root;
 static Material iron,stone;
 static Vector3 Y=Vector3.up,X=Vector3.right,Z=Vector3.forward;
 const float H=121.5f;
 static GameObject Part(string name,Vector3 pos,Vector3 size,Material mat,bool collider=true){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root,true);g.transform.position=pos;g.transform.localScale=size;
 if(mat)g.GetComponent<Renderer>().sharedMaterial=mat;else g.GetComponent<Renderer>().enabled=false;
 if(!collider)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
 }
 static float Ground(Vector3 v)=>Physics.RaycastAll(v+150*Y,Vector3.down,100,~0,QueryTriggerInteraction.Ignore).First(h=>h.collider is TerrainCollider).point.y;
 static void Flight(Vector3 a,Vector3 b){
 var d=b-a;var rot=Quaternion.LookRotation(d);
 var normal=rot*Y;
 Part("梯面碰撞",(a+b)*.5f-normal*.1f,new Vector3(3.4f,.2f,d.magnitude+.04f),null).transform.rotation=rot;
 int count=Mathf.CeilToInt(d.y/.18f);
 for(int i=0;i<count;i++){
 var q=a+d*((i+.5f)/count);
 Part("钢踏步",q-Y*.093f,new Vector3(3.5f,.195f,Mathf.Abs(d.z)/count+.01f),iron,false);}
 foreach(int sign in new[]{-1,1}){
 var offset=sign*X*1.68f;
 foreach(float h in new[]{-.2f,.5f,1.05f})Part("梁栏",(a+b)/2+offset+Y*h,new Vector3(.11f,h<0?.38f:.09f,d.magnitude+.08f),iron,false).transform.rotation=rot;
 Part("护栏碰撞",(a+b)/2+offset+.48f*Y,new Vector3(.12f,1.15f,d.magnitude+.1f),null).transform.rotation=rot;
 for(int j=0;j<=10;j++){
 var q=a+d*j/10f+offset;Part("立柱",q+.43f*Y,new Vector3(.1f,1.3f,.1f),iron,false);
 if(j%5==0&&q.y>108)Part("支撑",new Vector3(q.x,(q.y+94)/2,q.z),new Vector3(.34f,q.y-94,.34f),iron);
 }}}
 static void Rail(Vector3 a,Vector3 b){
 var d=b-a;
 var rot=Quaternion.LookRotation(d);
 foreach(float h in new[]{.5f,1.05f})Part("防坠栏",(a+b)/2+Y*h,new Vector3(.11f,.1f,d.magnitude),iron,false).transform.rotation=rot;
 Part("护栏碰撞",(a+b)/2+Y*.53f,new Vector3(.12f,1.1f,d.magnitude),null).transform.rotation=rot;
 int n=Mathf.CeilToInt(d.magnitude/1.8f);
 for(int i=0;i<=n;i++)Part("栏柱",a+d*i/n+Y*.52f,new Vector3(.1f,1.1f,.1f),iron,false);
 }
 static void Stairs(int sign){
 int shift=sign>0?20:0;float x=1086+sign*81;
 var a=new Vector3(x,0,1041+shift);a.y=Ground(a)-.04f;
 var b=new Vector3(x,(a.y+H)/2,1057+shift);
 var c=b+3*Z;var d=new Vector3(x,H,1076+shift);
 Flight(a,b);Flight(c,d);
 Part("休息平台",b+1.5f*Z-.15f*Y,new Vector3(3.5f,.3f,3.04f),iron);
 foreach(int k in new[]{-1,1})Rail(b+X*k*1.68f,c+X*k*1.68f);
 Part("登城平台",d+2*Z+X*sign*3.6f-.2f*Y,new Vector3(11,.4f,4.05f),iron);
 var side=sign*X;
 Rail(d-1.68f*side,d-1.68f*side+Z*4);
 Rail(d+1.68f*side,d+6.65f*side);
 Rail(d-1.68f*side+Z*4,d+6.65f*side+Z*4);
 Rail(d+6.65f*side-3*Z,d+6.65f*side);
 Rail(d+6.65f*side+4*Z,d+6.65f*side+7*Z);
 foreach(int k in new[]{-1,1}){
 var support=d+side*1.66f+Z*(2+k*1.8f);
 Part("登城平台立柱",support-12*Y,new Vector3(.34f,24,.34f),iron);
 }
 Debug.Log("STAIR "+a+" "+d);
 }
 static void Wall(Vector3 center,int angle,bool entry){
 var file=AssetDatabase.GetAllAssetPaths().First(p=>p.EndsWith("/Strong Walls/StrongWall00.prefab"));
 var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(file),root);
 g.name="外墙 "+center;
 var rot=Quaternion.Euler(0,angle,0);
 g.transform.SetPositionAndRotation(center+Y*(H-11.1f)-rot*Z*5,rot);
 foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=false;
 foreach(Transform t in g.transform){
 if(t.name.StartsWith("GroundFloor")||(entry&&(t.name.StartsWith("WoodFence")||t.name.StartsWith("BrickLine"))))t.gameObject.SetActive(false);
 }
 var axis=rot*Z;
 Part("石墙基础",center+Y*((H+89)/2),new Vector3(10,H-89,6),stone).transform.rotation=rot;
 Part("城垛碰撞",center-axis*3.4f+Y*(H+.43f),new Vector3(10,1,.55f),null).transform.rotation=rot;
 if(!entry)Part("内沿护栏",center+axis*2.35f+Y*(H+.54f),new Vector3(10,1.1f,.18f),null).transform.rotation=rot;
 }
 public static void Run(){
 var sc=EditorSceneManager.OpenScene(path);
 var existing=GameObject.Find("ExpandedFortressPerimeter");if(existing)Object.DestroyImmediate(existing);
 var dir="../ExpansionBackup"+System.DateTime.Now.ToString("yyyyMMddHHmmss");Directory.CreateDirectory(dir);
 File.Copy(path,dir+"/W2_Stronghold.unity");
 var surface=Object.FindObjectOfType<NavMeshSurface>();var saved=surface.navMeshData;
 File.Copy(AssetDatabase.GetAssetPath(saved),dir+"/Nav.asset");
 var core=GameObject.Find("RealisticFortress_Core").transform;
 iron=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ApocalypticWasteland/UrbanAssets/Prefabs/MetalStairs.prefab").GetComponent<Renderer>().sharedMaterial;
 stone=core.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).First(m=>m&&m.mainTexture&&(m.name.ToLower().Contains("brick")||m.name.ToLower().Contains("stone")));
 var stable="Assets/Art/RealisticFortress/PerimeterStone.mat";
 var savedStone=AssetDatabase.LoadAssetAtPath<Material>(stable);
 if(!savedStone){savedStone=new Material(Shader.Find("Standard"));savedStone.mainTexture=stone.mainTexture;savedStone.color=Color.gray*.85f;savedStone.SetFloat("_Glossiness",.12f);savedStone.mainTextureScale=new Vector2(3,6);AssetDatabase.CreateAsset(savedStone,stable);}
 stone=savedStone;
 foreach(var t in Object.FindObjectsOfType<Transform>().Where(t=>t.name.Contains("城墙登高梯")||t.name.Contains("城墙登梯落脚平台")))t.gameObject.SetActive(false);
 root=new GameObject("ExpandedFortressPerimeter").transform;root.SetParent(core,true);
 for(int i=0;i<17;i++){
 float x=1006+i*10;
 Wall(new Vector3(x,0,1018),0,false);
 if(x!=1136&&x!=1146&&x!=1156)Wall(new Vector3(x,0,1158),180,i==3);
 }
 for(int i=0;i<13;i++){
 float z=1028+i*10;
 Wall(new Vector3(996,0,z),90,i==5);
 Wall(new Vector3(1176,0,z),-90,i==7);
 }
 foreach(int sign in new[]{-1,1}){
 Stairs(sign);
 foreach(int j in new[]{-1,1}){
 var q=new Vector3(1086+sign*90,H,1088+j*70);
 Part("角台",q-16*Y,new Vector3(10,32,10),stone);
 Part("角台外垛",q+X*sign*4.5f+.52f*Y,new Vector3(1,1.04f,10),stone);
 Part("角台外垛",q+Z*j*4.5f+.52f*Y,new Vector3(9,1.04f,1),stone);
 }}
 for(int k=-1;k<=1;k+=2){
 var pos=new Vector3(1086+k*90,H,1018);
 Part("观察台补给箱",pos+X*k*2+Y*.48f,new Vector3(1.05f,.96f,1.55f),iron).AddComponent<WallAmmo>();
 }
 // Reconnect the old raised causeway without leaving a ramp outside the curtain wall.
 foreach(var t in core.Find("FortressSpatialBatches").Cast<Transform>()){
 if(!t.name.StartsWith("FortressCell_")||!int.TryParse(t.name.Substring(13),out var id)||id<529||id>545)continue;
 if(t.GetComponentInChildren<Renderer>()&&Mathf.Abs(t.GetComponentInChildren<Renderer>().bounds.center.x-1036.43f)<2)t.gameObject.SetActive(false);
 }
 foreach(var col in core.GetComponentsInChildren<Collider>()){
 var bounds=col.bounds;
 if(Mathf.Abs(bounds.center.x-1036.43f)<1.7f&&bounds.center.z>1140.6f&&bounds.center.z<1166&&bounds.size.x<4&&bounds.size.z<20)col.enabled=false;
 }
 Part("北侧连桥引台",new Vector3(1036.45f,116.52f,1141.55f),new Vector3(3.5f,.45f,2.4f),iron);
 Flight(new Vector3(1036.45f,116.74f,1142.7f),new Vector3(1036.45f,H,1154));
 Part("北侧连桥平台",new Vector3(1036.45f,H-.2f,1155),new Vector3(3.5f,.4f,2.1f),iron);
 foreach(int k in new[]{-1,1}){
 var edge=new Vector3(1036.45f+1.68f*k,H,1155.65f);
 Rail(edge,edge+X*k*2.8f);
 Rail(edge,edge-1.65f*Z);
 }
 var merchant=Object.FindObjectsOfType<SurvivalMerchant>().OrderByDescending(m=>m.transform.position.z).First().transform;
 if(Vector3.Distance(merchant.position,new Vector3(1454,104,1225))<.6f){
 var v=new Vector3(1454,0,1225);
 merchant.position=v+Y*(Ground(v)+.01f);
 merchant.forward=-Z;
 }
 var gate=new Vector3(1146,H,1158);
 Part("北门防守台",gate-Y*1.25f,new Vector3(30,2.5f,7),stone);
 foreach(int k in new[]{-1,1}){
 Part("门楼",gate+X*k*13-Y*14,new Vector3(4,28,7),stone);
 Part("北门胸墙",gate+Z*k*3.3f+Y*.48f,new Vector3(30,.96f,.45f),stone);}
 Physics.SyncTransforms();
 var wardGate=NorthWard.Build(root,dir);
 wardGate.GetComponent<Collider>().enabled=false;
 VerifyOpenScene();
 wardGate.GetComponent<Collider>().enabled=true;
 if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("save");
 var doors=Object.FindObjectsOfType<DoorInteractable>();
 foreach(var d in doors)d.transform.rotation*=Quaternion.Euler(0,d.openAngle,0);
 Physics.SyncTransforms();
 wardGate.SetActive(false);
 surface.BuildNavMesh();surface.RemoveData();EditorUtility.CopySerialized(surface.navMeshData,saved);surface.navMeshData=saved;surface.AddData();EditorUtility.SetDirty(saved);AssetDatabase.SaveAssets();
 var hero=Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
 wardGate.SetActive(true);
 foreach(var dest in new[]{new Vector3(1005,105,1040),new Vector3(1167,106,1060),new Vector3(1454,104,1225),MedusaHorror.Gameplay.VillageTrail.Safe,new Vector3(996,H,1078),new Vector3(1176,H,1098)}){
 var p=new UnityEngine.AI.NavMeshPath();
 bool ok=UnityEngine.AI.NavMesh.SamplePosition(hero.transform.position,out var from,4,-1)&&UnityEngine.AI.NavMesh.SamplePosition(dest,out var to,3,-1)&&UnityEngine.AI.NavMesh.CalculatePath(from.position,to.position,-1,p);
 Debug.Log("ROUTE "+dest+" "+ok+" "+p.status);
 }
 SiegeSceneAudit.Render("村口补给",new Vector3(1454,106,1221),merchant.position+Y);
 SiegeSceneAudit.Render("东侧内梯",new Vector3(1149,113,1060),new Vector3(1167,113,1075));
 Debug.Log("SAVED "+dir);
 }
 public static void Verify(){EditorSceneManager.OpenScene(path);Physics.SyncTransforms();VerifyOpenScene();}
 static void VerifyOpenScene(){
 var hero=Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
 var cc=hero.GetComponent<CharacterController>();var orig=hero.transform.position;
 void Walk(Vector3 pos,Vector3 dir,float dist,string test){
 cc.enabled=false;hero.transform.position=pos;cc.enabled=true;Physics.SyncTransforms();
 for(int i=0;i<Mathf.RoundToInt(dist/.05f);i++)cc.Move(dir*.05f+Vector3.down*.035f);
 Debug.Log("TRAVEL "+test+" "+hero.transform.position);
 if(Vector3.ProjectOnPlane(hero.transform.position-pos-dir*dist,Y).magnitude>1)throw new System.Exception("通行受阻 "+test);}
 foreach(int k in new[]{-1,1}){
 var p=new Vector3(1086+k*81,0,k>0?1060:1040);p.y=Ground(p)+.34f;
 Walk(p,Z,38,"up");Walk(hero.transform.position,X*k,9,"cross");
 Walk(hero.transform.position,Z,10,"patrol");
 Walk(new Vector3(p.x,H+.2f,p.z+38),-Z,38,"down");}
 Walk(new Vector3(1036.45f,117,1138),Z,20,"bridge");
 var loop=new Vector3(996,H+.2f,1018);
 foreach(var leg in new[]{Z*140,X*180,-Z*140,-X*180}){
 Walk(loop,leg.normalized,leg.magnitude,"loop");loop=hero.transform.position;}
 Walk(new Vector3(1138,105.95f,1150),Z,16,"side-out");
 Walk(hero.transform.position,-Z,16,"side-return");
 var shutter=Object.FindObjectsOfType<WardService>().First(s=>s.shutter).GetComponent<Collider>();
 var enabled=shutter.enabled;shutter.enabled=false;
 Walk(new Vector3(1146,105.95f,1150),Z,16,"gate");
 Walk(hero.transform.position,-Z,16,"gate-return");shutter.enabled=enabled;
 cc.enabled=false;hero.transform.position=orig;cc.enabled=true;
 RealisticFortressIntegration.Shot("扩城后.png",new Vector3(1086,290,1088),new Vector3(1086,105,1088),true,104);
 }
}
