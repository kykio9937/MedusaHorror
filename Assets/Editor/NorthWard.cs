using UnityEngine;
using Use=MedusaHorror.Gameplay.WardService.Use;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
public static class NorthWard {
 const string path="Assets/Scenes/W2_Stronghold.unity";
 static string[] files;
 static GameObject Model(string name){
 if(files==null)files=AssetDatabase.GetAllAssetPaths().Where(p=>p.EndsWith(".prefab")&&(p.Contains("Stronghold Village/")||p.Contains("ApocalypticWasteland/")||p.Contains("SubwayStation/"))).ToArray();
 return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(files.First(p=>p.EndsWith("/"+name+".prefab"))));}
 static Bounds Box(GameObject g){var rs=g.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r is MeshRenderer).ToArray();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}

 static Transform root;
 static Terrain land;
 static Material stone;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static float Height(float x,float z)=>land.SampleHeight(V(x,0,z))+land.transform.position.y;
 static void Grade(){
 var t=land.terrainData;
 float step=t.size.x/(t.heightmapResolution-1);
 int x0=(int)(996/step),z0=(int)(1018/step),nx=(int)(201/step),nz=(int)(180/step);
 var h=t.GetHeights(x0,z0,nx,nz);
 float Blend(float x,float z,float a,float b,float w,float d,float edge){
 float r=Mathf.Max(Mathf.Abs(x-a)-w,Mathf.Abs(z-b)-d);
 return 1-Mathf.SmoothStep(0,1,Mathf.Clamp01(r/edge));}
 for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
 float x=(x0+i)*step,z=(z0+j)*step;
 void Pad(float a,float b,float w,float d,float edge,float y){
 h[j,i]=Mathf.Lerp(h[j,i],y/t.size.y,Blend(x,z,a,b,w,d,edge));}
 Pad(1146,1156,21,15,9,105.6f);
 Pad(1135,1141,14,10,7,105.6f);
 Pad(1148,1091,11,26,6,105.6f);
 Pad(1018,1095,9,27,5,106);
 Pad(1094,1033,23,9,5,105.7f);
 }
 t.SetHeights(x0,z0,h);
 bool Clear(float x,float z)=> x>=1125&&x<1169&&z>=1129&&z<=1174||x>=1137&&x<=1159&&z>=1065&&z<=1117||x>=1009&&x<=1027&&z>=1068&&z<=1122||x>=1071&&x<=1117&&z>=1024&&z<=1042;
 t.SetTreeInstances(t.treeInstances.Where(q=>!Clear(q.position.x*t.size.x,q.position.z*t.size.z)).ToArray(),true);
 if(t.detailResolution>0){
 float ds=t.size.x/t.detailResolution;
 int a=(int)(996/ds),b=(int)(1018/ds),w=(int)(192/ds),d=(int)(168/ds);
 for(int l=0;l<t.detailPrototypes.Length;l++){
 var layer=t.GetDetailLayer(a,b,w,d,l);
 for(int j=0;j<d;j++)for(int i=0;i<w;i++)if(Clear((a+i)*ds,(b+j)*ds))layer[j,i]=0;
 t.SetDetailLayer(a,b,l,layer);}}
 land.Flush();EditorUtility.SetDirty(t);
 W2ConnectedWorldSetup.BuildRoad(land);
 }
 static GameObject Place(string id,float x,float z,float yaw=0,float scale=1,float? y=null,float bury=.04f){
 var go=Model(id);go.transform.SetParent(root,true);
 go.transform.rotation=Quaternion.Euler(0,yaw,0);go.transform.localScale*=scale;
 var b=Box(go);go.transform.position+=V(x,(y??Height(x,z))-bury,z)-V(b.center.x,b.min.y,b.center.z);
 foreach(var c in go.GetComponentsInChildren<Camera>())c.enabled=false;
 foreach(var c in go.GetComponentsInChildren<AudioListener>())c.enabled=false;
 foreach(var c in go.GetComponentsInChildren<Light>())c.enabled=false;
 if(!go.GetComponentsInChildren<Collider>().Any(c=>c.enabled&&!c.isTrigger)){
 foreach(var f in go.GetComponentsInChildren<MeshFilter>())if(f.sharedMesh&&f.GetComponent<Renderer>()&&f.GetComponent<Renderer>().enabled)f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;}
 return go;
 }
 static WardService Service(GameObject g,Use use){
 var a=g.AddComponent<WardService>();a.service=use;g.name=use+" · "+g.name;
 return a;
 }
 static GameObject Block(string label,Vector3 p,Vector3 size){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=label;g.transform.SetParent(root,true);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=stone;return g;}
 static void Masonry(Transform wall){
 var assets=AssetDatabase.GetAllAssetPaths();
 Texture Tex(string file)=>AssetDatabase.LoadAssetAtPath<Texture>(assets.First(p=>p.EndsWith("/"+file+".png")));
 stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/RealisticFortress/PerimeterStone.mat");
 stone.mainTexture=Tex("StoneWall02_Diffuse");stone.color=new Color(.48f,.49f,.48f);
 stone.SetTexture("_BumpMap",Tex("StoneWall02_Normal"));stone.EnableKeyword("_NORMALMAP");
 stone.mainTextureScale=new Vector2(2.5f,8);EditorUtility.SetDirty(stone);
 foreach(var r in wall.GetComponentsInChildren<MeshRenderer>()){
 if(r.sharedMaterial!=stone)continue;
 var size=r.transform.lossyScale;
 int x=Mathf.Max(1,Mathf.RoundToInt(Mathf.Max(size.x,size.z)/4)),y=Mathf.Max(1,Mathf.RoundToInt(size.y/4));
 string file="Assets/Art/RealisticFortress/Stone_"+x+"x"+y+".mat";
 var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
 if(!mat){mat=new Material(stone);AssetDatabase.CreateAsset(mat,file);}
 mat.CopyPropertiesFromMaterial(stone);mat.mainTextureScale=new Vector2(x,y);EditorUtility.SetDirty(mat);r.sharedMaterial=mat;}
 }
 static Material wallWood()=>root.parent.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).First(m=>m&&m.name=="WoodPlanks00");
 static GameObject Gate(){
 // Apertures at 1138 (pedestrians) and 1146 (road).
 Block("侧墙",V(1135.75f,112,1158),V(1.5f,14,5));
 Block("小门过梁",V(1138,114,1158),V(3,10,5));
 Block("门柱",V(1140.6f,112,1158),V(2.2f,14,5));
 Block("右侧门墙",V(1153.65f,112,1158),V(6.7f,14,5));
 Block("闸门上梁",V(1146,115.6f,1158),V(8.6f,6.8f,5));
 var gate=new GameObject("北门升降闸");gate.transform.SetParent(root,true);gate.transform.position=V(1146,108.8f,1158);
 foreach(int k in new[]{-1,1}){
 var g=Place("GateBig00",1146+k*2.15f,1158,k<0?0:180,1.14f,105.6f);
 g.transform.localScale=Vector3.Scale(g.transform.localScale,V(1,1.09f,1));
 var b=Box(g);g.transform.position+=Vector3.up*(105.54f-b.min.y);
 foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=false;
 g.transform.SetParent(gate.transform,true);}
 var backing=Block("闸门内衬",V(1146,108.8f,1158),V(8.55f,6.55f,.12f));
 backing.GetComponent<Renderer>().sharedMaterial=wallWood();
 backing.GetComponent<Collider>().enabled=false;backing.transform.SetParent(gate.transform,true);
 foreach(int k in new[]{-1,1}){
 foreach(float x in new[]{1135.9f,1140.1f,1151.1f,1155.9f}){
 Block("门楼扶壁",V(x,112,1158+2.65f*k),V(.86f,14,1.1f));
 Block("扶壁柱脚",V(x,106.25f,1158+2.8f*k),V(1.2f,1.8f,1.3f));}
 Block("门楣",V(1146,112.6f,1158+2.65f*k),V(11.6f,.85f,.95f));
 Block("侧门楣",V(1138,109.35f,1158+2.65f*k),V(4.6f,.7f,.92f));
 foreach(float x in new[]{1138f,1146f}){
 var light=new GameObject("通道照明").AddComponent<Light>();light.transform.SetParent(root,true);light.transform.position=V(x,108.3f,1158+2*k);light.range=5;light.intensity=1.5f;light.color=new Color(1,.71f,.43f);}
 }
 gate.AddComponent<BoxCollider>().size=V(8.6f,6.7f,.45f);
 var obstacle=gate.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.size=V(8.6f,6.7f,.6f);obstacle.carving=true;obstacle.carveOnlyStationary=false;
 var a=Service(gate,Use.Gate);a.shutter=gate.transform;
 foreach(int k in new[]{-1,1}){
 var trigger=new GameObject("闸门拉杆");trigger.transform.SetParent(root,true);trigger.transform.position=V(1141,106.8f,1158+k*2.8f);
 var lever=Place("SM_Generator",1141,1158+k*2.85f,0,.95f,106.4f);lever.transform.SetParent(trigger.transform,true);
 trigger.AddComponent<BoxCollider>().isTrigger=true;
 Service(trigger,Use.Gate).control=a;}
 return gate;
 }

 static void Districts(){
 Service(Place("SM_Generator",1132,1149,90,1.9f),Use.Dispatch);
 Service(Place("SacksBunch00",1155,1152),Use.Patrol);
 Place("MetalSlum2",1131,1141,90,.78f);
 foreach(int k in new[]{-1,1}){
 Place("MetalTriangleBaricade1",1146+k*13,1166,90,1.2f);
 Place("SacksBunch00",1146+k*13,1163,90);}
 Place("StreetMarket00",1018,1090,90,.83f);
 Service(Place("FoodBox00",1017,1085,90,1.4f),Use.Shop);
 Place("SacksBunch00",1014,1085);
 foreach(float x in new[]{1015f,1020f}){
 var counter=Place("Table007",x,1088,0,.85f);
 float top=Box(counter).max.y;
 Place("FoodBox01",x,1088,90,.78f,top,.015f);
 Place("Barrel1",x,1091);}
 Place("Barrel1",1014,1092);
 Place("SacksBunch00",1021,1091,0,.72f);
 Place("SacksBunch00",1130,1149,45,.85f);
 Place("Barrel1",1133.7f,1149);
 Place("Barrel1",1134.5f,1149);
 Place("SmallRack00b",1145,1103,90,.85f);
 Place("SacksBunch00",1153,1103,90,.8f);
 Place("RuralHouse00",1018,1109,90,.8f);
 Place("MetalSlum2",1018,1075,180,.9f);
 Service(Place("FoodBox00",1023,1075,0,1.6f),Use.Bunk);
 Place("MetalSlum2",1149,1109,90);
 Service(Place("SacksBunch00",1149,1103),Use.Depot);
 Place("MetalSlum2",1149,1072,180,.87f);
 Service(Place("FoodBox00",1149,1078,90,1.6f),Use.Bunk);
 for(int j=0;j<3;j++){
 Place("Target00",1156,1086+4*j,90,.87f).AddComponent<TrainingDummy>();
 Place("Barrel1",1141,1086+4*j);}
 Service(Place("Well",1095,1033,0,1,null,.78f),Use.Pump);
 Service(Place("SM_Generator",1104,1033,90,2.25f),Use.Generator);
 Place("Barrel1",1106,1034);Place("Barrel1",1106,1033);
 for(int j=0;j<3;j++){
 for(int k=1;k<=3;k++)Place("PlanterGarden00",1076+5*j,1033-1.5f*k,0,1.3f);
 var g=Place("PlanterGarden00",1076+5*j,1033,0,1.3f);
 if(j==2)Service(g,Use.Garden);}
 foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
 float x=1086+90*i-2.8f*i,z=1088+70*j-2.6f*j;
 var post=Service(Place("SM_Generator",x,z,0,1.4f,121.5f),Use.Lamp);
 var socket=Block("探照灯支柱",V(x,123,z),V(.18f,3,.18f));
 var head=Place("Barrel1",x,z,0,.65f,124.3f);
 var pivot=new GameObject("探照灯").transform;pivot.SetParent(root,true);pivot.position=V(x,124.65f,z);pivot.forward=V(i,-.65f,j);
 head.transform.RotateAround(pivot.position,Vector3.up,45);
 head.transform.rotation=Quaternion.FromToRotation(Vector3.up,pivot.forward);
 head.transform.position+=pivot.position-Box(head).center;
 var l=pivot.gameObject.AddComponent<Light>();l.type=LightType.Spot;l.spotAngle=52;l.intensity=8;l.range=55;l.color=new Color(1,.88f,.62f);l.enabled=false;post.beam=l;
 }
 }
 public static GameObject Build(Transform wall,string backup){
 land=Object.FindObjectOfType<Terrain>();
 foreach(var file in new[]{AssetDatabase.GetAssetPath(land.terrainData),"Assets/Art/RealisticFortress/FortressVillageRoad.asset","Assets/Art/RealisticFortress/PerimeterStone.mat"})File.Copy(file,backup+"/"+Path.GetFileName(file));
 root=new GameObject("北门与外城街区").transform;root.SetParent(wall,true);
 Grade();stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/RealisticFortress/PerimeterStone.mat");
 var gate=Gate();Districts();Masonry(wall);
 foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
 var ms=r.sharedMaterials;
 if(ms.Any(m=>!m||m.name=="Default-Material"))r.sharedMaterials=ms.Select(m=>!m||m.name=="Default-Material"?wallWood():m).ToArray();}
 foreach(var p in new[]{V(1092,109,1035),V(1080,109,1035),V(1018,109,1086),V(1149,109,1102)}){
 var lamp=new GameObject("街灯").AddComponent<Light>();lamp.transform.SetParent(root,true);lamp.transform.position=p;lamp.intensity=2;lamp.range=12;lamp.color=new Color(1,.83f,.61f);}
 Physics.SyncTransforms();
 SiegeSceneAudit.Render("东区训练场",V(1138,109,1087),V(1153,107,1094));
 SiegeSceneAudit.Render("北门整修",V(1134,109,1132),V(1144,110,1158));
 SiegeSceneAudit.Render("北门正面",V(1145,108,1140),V(1146,110,1158));
 SiegeSceneAudit.Render("南区菜园",V(1091,110,1042),V(1087,106,1033));
 SiegeSceneAudit.Render("西侧集市",V(1026,109,1080),V(1018,107,1090));
 return gate;
 }
}
