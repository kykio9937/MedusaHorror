using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using MedusaHorror.Gameplay;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.AI;

public static class FacilityBuild
{
 static Transform hall;
 static Material metal,wall;
 static Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
 static GameObject Box(string name,Vector3 pos,Vector3 size,Material mat,bool solid=true){
    var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
    o.name=name;o.transform.SetParent(hall,true);o.transform.position=pos;o.transform.localScale=size;
    o.GetComponent<Renderer>().sharedMaterial=mat;
    if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
    return o;
 }
 static FacilityDoor Door(string name, Vector3 pos,bool east,float width,int access,params Transform[] leaves){
    var t=new GameObject(name).transform;t.SetParent(hall,true);t.position=pos+Y*1.08f;
    if(east)t.rotation=Quaternion.Euler(0,90,0);
    var box=t.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(width,2.16f,.26f);box.isTrigger=true;
    var d=t.gameObject.AddComponent<FacilityDoor>();d.clearance=access;
    d.barrier=t.gameObject.AddComponent<BoxCollider>();d.barrier.size=box.size;
    d.leaves=leaves;d.travel=new Vector3[leaves.Length];
    for(int i=0;i<leaves.Length;i++){
        var leaf=leaves[i];
        foreach(var tr in leaf.GetComponentsInChildren<Transform>(true))tr.gameObject.isStatic=false;
        foreach(var c in leaf.GetComponentsInChildren<Collider>(true))c.enabled=false;
        var dir=east?Z:X;
        d.travel[i]=dir*(leaves.Length==2 ? Mathf.Sign(Vector3.Dot(leaf.position-pos,dir))*(width*.5f+.08f):width+.08f);
        if(name.StartsWith("实验舱"))d.travel[i]=Y*2.25f;
    }
    return d;
 }
 static void Passage(float a,float b,float y,float z,float fall=0){
    float len=b-a;
    Vector3 center=X*((a+b)/2)+Y*(y-fall/2)+Z*z;
    float angle=-Mathf.Atan2(fall,len)*Mathf.Rad2Deg;
    var rotate=Quaternion.Euler(0,0,angle);
    float length=Mathf.Sqrt(len*len+fall*fall);
    void Strip(string n,float h,float dz,float height,float width,Material m){
        var o=Box(n,center+Y*h+Z*dz,new Vector3(length+.02f,height,width),m);
        o.transform.rotation=rotate;
    }
    Strip("防滑通道",-.085f,0,.16f,2.7f,metal);
    Strip("顶板",3,0,.15f,2.8f,wall);
    foreach(int side in new[]{-1,1}){
        Strip("防火隔墙",1.37f,side*1.32f,3.6f,.14f,wall);
        Strip("扶手",.95f,side*1.18f,.07f,.1f,metal);
        Strip("踢脚线",.13f,side*1.2f,.26f,.1f,metal);
    }
    if(fall>0)for(int i=0;i<16;i++){
       Box("消防踏步",new Vector3(a+len*(i+.5f)/16,y-fall*(i+.5f)/16-.055f,z),new Vector3(len/16,.24f,2.49f),metal,false);
    }
    var lamp=Box("应急灯",center+Y*2.78f,new Vector3(.28f,.08f,1.25f),metal,false);
    var light=lamp.AddComponent<Light>();light.range=6;light.intensity=2;light.color=new Color(.75f,.9f,1);
 }
 static void Cut(Transform area,Vector3 center,float depth,float width){
    var opening=new Bounds(center+Y*1.09f,new Vector3(depth,2.04f,width));
    foreach(var r in area.GetComponentsInChildren<MeshRenderer>()){
        var b=r.bounds;
        if(!b.Intersects(opening)||b.size.x>depth+1||b.size.y<.3f)continue;
        Debug.Log("CUT "+r.name+" "+b);
        r.enabled=false;
    }
    Physics.SyncTransforms();
    foreach(var c in Physics.OverlapBox(opening.center,opening.extents)){
        if(c.transform.IsChildOf(area)&&c.bounds.size.x<depth+1)c.enabled=false;
    }
    for(int i=-1;i<=1;i+=2)Box("门侧封板",center+Z*i*(width/2+.62f)+Y*1.5f,new Vector3(.16f,3.4f,1.24f),wall);
    Box("门楣",center+Y*2.72f,new Vector3(.17f,.9f,width),wall);
 }
 public static void Run(){
    var scene=EditorSceneManager.OpenScene("Assets/Scenes/W1_Hospital.unity");
    var r=Object.FindObjectOfType<IsolationRoute>();
    var n=r.nodes;
    var h=n[0].parent;var p=n[3].parent;var lab=n[6].parent;
    if(n[3].position.x<100)throw new System.Exception("Already connected");
    hall=new GameObject("设施连廊").transform;hall.SetParent(h,true);
    Material Mat(string key)=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.FindAssets(key+" t:Material",new[]{"Assets/W1Full"}).Select(AssetDatabase.GUIDToAssetPath).First(a=>a.EndsWith("/"+key+".mat")));
    metal=Mat("Floor_1");wall=Mat("Concrete Lined Wall");
    p.position+=new Vector3(-142,-3,-5.8f);
    lab.RotateAround(Vector3.zero,Y,180);lab.position+=new Vector3(397.44f,-3,-13.9f);
    Physics.SyncTransforms();
    var leaves=h.GetComponentsInChildren<MeshRenderer>().Where(m=>m.name.Contains("Hallway_Door_02a_LOD0")&&m.transform.position.x>5).Select(m=>m.transform.parent).ToArray();
    Cut(h,new Vector3(6.18f,-.2f,.2f),.48f,1.94f);
    foreach(var leaf in leaves)foreach(var mr in leaf.GetComponentsInChildren<MeshRenderer>())mr.enabled=true;
    Door("检查室双开门",new Vector3(5.92f,-.2f,.2f),true,2,0,leaves);
    Passage(5.96f,10,-.2f,.2f);
    Passage(10,15.6f,-.2f,.2f,2.8f);
    Passage(15.6f,18.2f,-3,.2f);
    Cut(p,new Vector3(18,-3,.2f),.92f,2);
    Passage(38,47.45f,-3,-11.8f);
    Cut(lab,new Vector3(47,-3,-11.8f),1.75f,2);
    foreach(var m in p.GetComponentsInChildren<MeshRenderer>().Where(m=>m.name=="door")){
       var t=m.transform;var frame=t.parent;
       t.rotation=frame.rotation;
       var pos=frame.position;
       bool east=Mathf.Abs(frame.forward.x)>.7f;
       Door("供电站防火门"+pos,pos,east,1.32f,pos.x>37?2:0,t);
    }
    foreach(var pair in lab.GetComponentsInChildren<MeshRenderer>().Where(m=>m.name=="Door_1_B").GroupBy(m=>m.transform.position.ToString("F0"))){
       var pos=pair.First().transform.position;
       Door("实验舱门"+pos,pos,pair.First().bounds.size.x<1,1.75f,0,pair.Select(m=>m.transform).ToArray());
    }
    foreach(var m in h.GetComponentsInChildren<MeshRenderer>().Where(m=>m.name=="SM_Hallway_Door_02a_LOD0"&&m.transform.position.x<0&&m.transform.position.x>-8)){
       var pos=m.transform.position;bool east=pos.x< -6;
       if(!east)continue;
       Door("病区门",pos+Z*.5f,true,1.05f,0,m.transform.parent);
    }
    var gate=new Vector3(9.4f,-.2f,.2f);
    var shutter=Box("隔离闸板",gate+Y*1.16f,new Vector3(.16f,2.32f,2.5f),metal,false);
    Door("消防楼梯门",gate,true,2.52f,1,shutter.transform).travel[0]=Y*2.45f;
    Box("闸机",gate+Y*2.65f,new Vector3(.44f,.65f,2.54f),wall);
    foreach(var panel in Object.FindObjectsOfType<IsolationConsole>()) panel.transform.position=n[panel.from*3+2].position+Y*1.27f;
    r.boss.transform.position=n[7].position;r.gate.transform.position=n[8].position;
    r.items[3].transform.position=n[4].position+Y*.78f;r.items[4].transform.position=n[5].position+Y*.78f;
    foreach(var d in Object.FindObjectsOfType<FacilityDoor>())d.barrier.enabled=false;
    Physics.SyncTransforms();
    for(float x=5;x<21;x+=.2f){
        var foot=new Vector3(x,-.2f-Mathf.Clamp01((x-10)/5.6f)*2.8f,.2f);
        foreach(var c in Physics.OverlapCapsule(foot+Y*.42f,foot+Y*1.55f,.33f,~0,QueryTriggerInteraction.Ignore)){
            Debug.Log("BLOCK "+x+" "+c.name+" "+c.bounds);
            if(!c.transform.IsChildOf(hall)&&c.bounds.size.y>.25f)c.enabled=false;
        }
    }
    Physics.SyncTransforms();
    if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("save");
    IsolationNavigation.Rebuild();
    foreach(var d in Object.FindObjectsOfType<FacilityDoor>()){
        d.barrier.enabled=true;Debug.Log("PORT "+d.name+" "+d.leaves.Length);
    }
    EditorSceneManager.SaveScene(SceneManagerActive());
 }
 static UnityEngine.SceneManagement.Scene SceneManagerActive()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene();
}
