using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using System.Linq;
using MedusaHorror.Gameplay;
using Role=MedusaHorror.Gameplay.StationNpcDialogue.Role;
public static class StationNpcSetup
{
    const string Folder="Assets/StationLife/";
    static Transform group;
    static string Find(string name)=>AssetDatabase.GetAllAssetPaths().First(x=>x.StartsWith("Assets/")&&x.EndsWith("/"+name,System.StringComparison.OrdinalIgnoreCase));
    static GameObject Root(string name,float x,float z,float yaw)
    {
        var go=new GameObject(name);
        go.transform.SetParent(group);
        go.transform.position=new Vector3(x,.02f,z);
        go.transform.rotation=Quaternion.Euler(0,yaw,0);
        return go;
    }
    static void Box(GameObject go,float height)
    {
        var b=go.AddComponent<BoxCollider>();b.isTrigger=true;b.center=Vector3.up*height*.5f;b.size=new Vector3(.68f,height,.68f);
    }
    static AnimationClip Clip(string n)=>AssetDatabase.LoadAllAssetsAtPath(Find("BasicMotions@"+n+".fbx")).OfType<AnimationClip>().First(c=>c.isHumanMotion&&c.isLooping&&!c.name.StartsWith("__"));
    static RuntimeAnimatorController Motion(string kind)
    {
        string path=Folder+kind+".controller";
        var ctrl=AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
        if(ctrl)return ctrl;
        ctrl=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm=ctrl.layers[0].stateMachine;
        var idle=sm.AddState("Wait");
        idle.motion=Clip(kind=="Seat"?"SitMed01":"Idle01");
        if(kind=="Walk"){
            ctrl.AddParameter("Moving",AnimatorControllerParameterType.Bool);
            var walk=sm.AddState("Walk");walk.motion=Clip("Walk01");
            var go=idle.AddTransition(walk);go.hasExitTime=false;go.duration=.2f;go.AddCondition(AnimatorConditionMode.If,0,"Moving");
            var stop=walk.AddTransition(idle);stop.hasExitTime=false;stop.duration=.2f;stop.AddCondition(AnimatorConditionMode.IfNot,0,"Moving");
        }
        return ctrl;
    }
    static void Person(Role role,string who,string model,float x,float z,float yaw,string variant,string kind="Wait",float end=0)
    {
        var go=Root(who,x,z,yaw);
        var talk=go.AddComponent<StationNpcDialogue>();talk.speaker=who;talk.role=role;
        if(end!=0)talk.patrolEnd=new Vector3(x,.02f,end);
        Box(go,kind=="Seat"?1.25f:1.75f);
        var child=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Find(model+".prefab")),go.transform,false);
        child.transform.localPosition=Vector3.zero;child.transform.localRotation=Quaternion.identity;
        foreach(var c in child.GetComponentsInChildren<Collider>(true))c.enabled=false;
        var a=child.GetComponentInChildren<Animator>();
        if(!a||!a.isHuman)throw new System.Exception("Avatar "+who);
        a.applyRootMotion=false;a.runtimeAnimatorController=Motion(kind);
        a.Rebind();a.Update(0);
        var bone=a.GetBoneTransform(kind=="Seat"?HumanBodyBones.Hips:HumanBodyBones.LeftFoot);
        child.transform.position+=Vector3.up*((kind=="Seat"?.73f:.12f)-bone.position.y);
        if(kind=="Seat")child.transform.position+=Vector3.ProjectOnPlane(go.transform.position-bone.position,Vector3.up);
        foreach(var r in child.GetComponentsInChildren<SkinnedMeshRenderer>()){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                var mat=mats[i];if(!mat||!mat.mainTexture)continue;
                string key=mat.mainTexture.name;
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+key.Substring(0,key.Length-2)+variant+".tga");
                if(!tex)continue;
                string path=Folder+mat.name+"_"+variant+".mat";
                var clone=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!clone){clone=new Material(mat);clone.mainTexture=tex;AssetDatabase.CreateAsset(clone,path);}
                mats[i]=clone;
            }
            r.sharedMaterials=mats;
        }
        Debug.Log("LIFE "+who+" "+a.GetBoneTransform(HumanBodyBones.Head).position);
    }
    static void Prop(Role role,string who,string file,float x,float z,float size)
    {
        var root=Root(who,x,z,0);var talk=root.AddComponent<StationNpcDialogue>();talk.role=role;talk.speaker=who;Box(root,1.25f);
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Find(file+".prefab")),root.transform,false);
        foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
        var rs=model.GetComponentsInChildren<Renderer>();
        Bounds BoundsOf(){var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
        model.transform.localScale*=size/BoundsOf().size.y;var bounds=BoundsOf();
        model.transform.position+=root.transform.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
    }
    static void Sign(string heading,float x,float y,float z,float yaw)
    {
        var root=Root(heading,x,z,yaw);
        root.transform.position+=Vector3.up*y;
        root.AddComponent<StationDisplay>().heading=heading;
        var panel=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(panel.GetComponent<Collider>());panel.transform.SetParent(root.transform,false);
        panel.transform.localScale=new Vector3(4.6f,1.08f,.05f);
        string path=Folder+"Display.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Unlit/Color"));m.color=new Color(.018f,.064f,.09f);AssetDatabase.CreateAsset(m,path);}
        panel.GetComponent<Renderer>().sharedMaterial=m;
    }
    public static void Run()
    {
        var sc=EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");
        if(!GameObject.Find("StationLife")){
            group=new GameObject("StationLife").transform;
            Person(Role.Resident,"旧村居民 · 许婶","Sci_Fi_Character_06_03",-6.54f,-15.4f,90,"02","Seat");
            Person(Role.Guard,"入口安保 · 陆川","Sci_Fi_Guard_01",-2.1f,-14,270,"02");
            Person(Role.Patrol,"巡逻员 · 沈放","Sci_Fi_Guard_01",11.5f,-11,180,"03","Walk",-18);
            Person(Role.Mechanic,"维修员 · 方宁","Omar_02",11.45f,-8,90,"03");
            Person(Role.Missing,"候车乘客 · 小满","Sci_Fi_Character_06_03",16.15f,-5,270,"03","Seat");
            Person(Role.Visitor,"霓虹旅客 · 洛青","Sci_Fi_Character_07_02",15.8f,-13,270,"03");
            Person(Role.Commuter,"通勤客 · 林渡","Omar_02",-2.05f,-2,180,"04","Walk",-5);
            Prop(Role.Luggage,"蓝线缝过的包","SM_Prop_Bag_",-5.55f,.5f,.55f);
            Prop(Role.Log,"东区检修记录","SM_Toolbox_01",15.75f,-18.8f,.7f);
            foreach(var e in Object.FindObjectsOfType<SubwayEncounter>()){
                bool west=e.name.EndsWith("A");
                e.transform.position=west?new Vector3(-2.1f,.76f,-18):new Vector3(11.5f,.76f,-3);
                e.encounterName=west?"西侧检修廊":"东侧检修廊";
                e.GetComponent<Collider>().isTrigger=true;
                e.GetComponent<Renderer>().enabled=false;
                var terminal=Object.Instantiate(Resources.Load<GameObject>("Transit/RelayTerminal"),e.transform,false);
                terminal.transform.localPosition=new Vector3(0,-.5f,0);
                terminal.transform.localScale=new Vector3(1.65f,.82f,.83f);
                foreach(var c in terminal.GetComponentsInChildren<Collider>())c.enabled=false;
            }
            Sign("01   站务中心    /    南端天桥  →",-6.97f,3.13f,-10,-90);
            Sign("↑   南端天桥    /    东站台换乘",-4,3.17f,-21,180);
            Sign("↑   东站台    /    前方登车",13.3f,3.2f,-9,0);
            Sign("02   城际列车    /    登车口",11.4f,3.16f,1.85f,0);
            var notice=Object.FindObjectOfType<TrainBoardPoint>().GetComponent<ProximityNotice>();
            if(notice)notice.description="按 F 选站，单程 200 信用点。";
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(sc);
            if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("save");
        }
        foreach(var display in Object.FindObjectsOfType<StationDisplay>()){
            if(display.textShader)continue;
            display.textShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/StationLife/StationText.shader");
            if(!display.textShader)throw new System.Exception("Missing StationText");
            var pos=display.transform.position;
            if(display.heading.StartsWith("↑   南"))pos=new Vector3(-4.8f,3.15f,-18.3f);
            if(display.heading.StartsWith("↑   东"))pos=new Vector3(14.1f,3.15f,-11.7f);
            if(display.heading.StartsWith("02"))pos=new Vector3(13.2f,3.15f,-1.8f);
            display.transform.position=pos;
            EditorSceneManager.MarkSceneDirty(sc);
        }
        foreach(var name in new[]{"SM_Blockout_Bin_3","SM_Blockout_Police_Barrier2_22","SM_Platform_Light_Fixture_26","SM_Platform_Light_Fixture_27","SM_Floor_Wires_2","SM_Floor_Wires_3","SM_Debris_6","SM_Debris_53","SM_Blockout_Beer_Bottle6"}){
            var g=GameObject.Find(name);
            if(!g || g.transform.position.y>1.2f)continue;
            g.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(g);
            EditorSceneManager.MarkSceneDirty(sc);
        }
        if(sc.isDirty&&!EditorSceneManager.SaveScene(sc))throw new System.Exception("W3 save");
        StationWalk.Run();
    }
}
