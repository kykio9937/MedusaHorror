using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Linq;
using MedusaHorror.Player;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.UI;

// 仅由指定命令启动，进入演示存档后才允许操作。
public sealed class NeonWalkCheck:MonoBehaviour
{
    ThirdPersonController hero;
    CharacterController cc;
    int failures;
    float started;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(!System.Environment.GetCommandLineArgs().Contains("-neonWalkCheck"))return;
        var go=new GameObject("NeonWalkCheck");DontDestroyOnLoad(go);go.AddComponent<NeonWalkCheck>();
    }
    static Vector3 At(float x,float z,float y=1)=>new Vector3(x,y,z);
    void Test(bool passed,string label)
    {
        if(!passed)failures++;
        Debug.Log("[City] "+(passed?"PASS ":"FAIL ")+label);
    }
    void Update()
    {
        if(Time.realtimeSinceStartup-started>420){Debug.LogError("[City] timeout");Finish(2);}
    }
    void Finish(int code)
    {
        InputReader.debugMove=Vector2.zero;
        InputReader.debugOverrideEnabled=InputReader.debugJumpPulse=InputReader.debugRun=InputReader.debugInteractPulse=false;
#if UNITY_EDITOR
        UnityEditor.SessionState.SetInt("walk.code",code);UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit(code);
#endif
    }
    void Place(Vector3 p,float yaw)
    {
        InputReader.debugMove=Vector2.zero;
        cc.enabled=false;hero.transform.position=p+Vector3.up*.12f;hero.SetYaw(yaw);hero.ResetVerticalMotion();cc.enabled=true;
    }
    IEnumerator Step(Vector3 dest)
    {
        float end=Time.time+6;
        while(Time.time<end){
            Vector3 delta=dest-hero.transform.position;delta.y=0;
            if(delta.magnitude<.24f)break;
            hero.SetYaw(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
            InputReader.debugMove=Vector2.up;yield return null;
        }
        InputReader.debugMove=Vector2.zero;
        yield return new WaitForSeconds(.18f);
        Test(Vector3.Distance(dest,hero.transform.position)<.65f,"步行 "+dest+" 实际 "+hero.transform.position);
    }
    IEnumerator Press()
    {
        InputReader.debugInteractPulse=true;
        yield return new WaitForSeconds(.5f);
    }
    // 后台运行时系统窗口可能没有交换缓冲区。直接从游戏相机读回街景，不包含 Overlay HUD。
    void CaptureView(string label)
    {
        if(!System.Environment.GetCommandLineArgs().Contains("-cityPhotos"))return;
        var cam=Camera.main;
        if(!cam||!cam.enabled){Test(false,"主相机不可用");return;}
        string folder=System.IO.Path.Combine(Application.dataPath,"..","CityViews");
        System.IO.Directory.CreateDirectory(folder);
        var old=RenderTexture.active;
        var target=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(960,540,24);
        var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,960,540),0,0);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,label+".png"),tex.EncodeToPNG());
        }
        finally{
            cam.targetTexture=target;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(tex);
        }
    }
    IEnumerator Start()
    {
        started=Time.realtimeSinceStartup;Application.runInBackground=true;Application.targetFrameRate=60;
        yield return new WaitForSecondsRealtime(1);
#if UNITY_EDITOR
        SaveSystem.BeginDemo(SaveSystem.CreateNewData());SaveSystem.Data.level=20;SaveSystem.Data.health=100;
        SceneManager.LoadScene("W4_NeonStreet");
#else
        while(!FindObjectOfType<MainMenuScreen>())yield return null;
        var menu=FindObjectOfType<MainMenuScreen>();
        menu.GetComponentsInChildren<Button>().First(b=>b.name=="Item3").onClick.Invoke();yield return null;
        menu.GetComponentsInChildren<Button>().First(b=>b.name=="Chapter6").onClick.Invoke();
#endif
        yield return new WaitForSecondsRealtime(3);
        while(SceneLoader.IsLoading||!NeonExperience.Instance)yield return null;
        yield return new WaitForSeconds(1.5f);
        if(!SaveSystem.DemoActive||SceneManager.GetActiveScene().name!="W4_NeonStreet"){Finish(3);yield break;}
        hero=FindObjectOfType<ThirdPersonController>();cc=hero.GetComponent<CharacterController>();
        InputReader.debugOverrideEnabled=true;
        SaveSystem.Data.coins=4000;
        var city=NeonExperience.Instance;
        Test(FindObjectsOfType<CrowdWalker>().Count(w=>w.HasRoute)==8,"八位行人路径");
        Test(city.Points.Count==9&&FindObjectsOfType<CityResident>().Length==2,"九处探索点和两位可交谈居民 "+city.Points.Count+"/"+FindObjectsOfType<CityResident>().Length);
        foreach(var shop in FindObjectsOfType<ShopPoint>()){
            Place(shop.transform.position-Vector3.forward*2,0);yield return new WaitForSeconds(.4f);yield return Press();
            CaptureView(shop.kind.ToString());
            Test(shop.IsOpen,shop.shopName+" F");
            if(shop.IsOpen){
                int cash=Wallet.Coins;
                if(shop.kind==ShopPoint.ShopKind.Weapon)Test(!shop.Buy(1)&&Wallet.Coins==cash,"强化前置");
                Test(shop.Buy(0)&&!shop.Buy(0)&&Wallet.Coins<cash,"购买和防重复 "+shop.shopName);
                shop.Close();yield return new WaitForSeconds(.3f);
            }
        }
        var house=FindObjectOfType<HousePurchase>();
        Place(At(-28,-56.45f),-90);yield return new WaitForSeconds(.35f);yield return Press();
        Test(!house.door.Locked,"购买公寓");
        Place(At(-28,-58),-90);yield return new WaitForSeconds(.35f);yield return Press();
        Test(house.door.IsOpen,"开门");
        yield return Step(At(-31.2f,-58));yield return Step(At(-32.95f,-58));
        hero.SetYaw(-90);yield return new WaitForSeconds(.4f);
        CaptureView("House");
        var travel=FindObjectOfType<FastTravelPoint>();
        yield return Press();
        Test(travel&&travel.IsOpen&&travel.TargetCount>0,"公寓接驳终端");
        if(travel&&travel.IsOpen)travel.Close();
        yield return new WaitForSeconds(.4f);
        yield return Step(At(-28,-58));
        Place(At(-4.65f,-142),-90);yield return new WaitForSeconds(.4f);yield return Press();
        CaptureView("Vendor");var rain=FindObjectOfType<NeonRain>();
        Test(rain&&!rain.GetComponentsInChildren<ParticleSystem>().Any(x=>x.isPlaying),"到达厅无雨");
        var vendor=FindObjectOfType<SurvivalShop>();int water=Inventory.Count("supply_water");
        Test(vendor&&vendor.Buy("supply_water","净水",20)&&Inventory.Count("supply_water")==water+1,"南港补给");
        if(vendor)vendor.Close();yield return new WaitForSeconds(.4f);
        foreach(var pt in city.Points){
            var path=new NavMeshPath();
            Test(NavMesh.CalculatePath(At(-20,-62),pt.transform.position,-1,path)&&path.status==NavMeshPathStatus.PathComplete,pt.label);
            if(pt.id<6)continue;
            Place(pt.transform.position-Vector3.forward*1.6f,0);yield return new WaitForSeconds(.35f);yield return Press();
            CaptureView("Supply"+pt.id);int count=Inventory.Items.Sum(i=>i.count);yield return Press();
            Test(!pt.HasSupply&&Inventory.Items.Sum(i=>i.count)==count,"F 领取一次 "+pt.label);
        }
        foreach(var leg in new[]{
            new[]{At(-48,-32),At(-62,-32)},new[]{At(-94,18),At(-92.5f,21),At(-92.5f,29)},new[]{At(-22,48),At(-10,48)},
            new[]{At(42,48),At(54,48)},new[]{At(54,0),At(54,10)},new[]{At(0,-42),At(2,-42),At(2,-49),At(0,-53)},
            new[]{At(0,-87),At(0,-103)},new[]{At(0,-121),At(0,-135),At(0,-150)} }){
            Place(leg[0],0);yield return new WaitForSeconds(.4f);InputReader.debugRun=true;
            for(int j=1;j<leg.Length;j++)yield return Step(leg[j]);
            InputReader.debugRun=false;
        }
        var spots=new[]{At(-20,-62),At(-28,-58),At(-20,-50),At(-20,-32),At(-44,-32),At(-64,-32),At(-84,-32),At(-100,-30),At(-92,-10,-3),At(-94,20),At(-150,-34),At(48,94),At(4,90),At(-80,46),At(-44,44),At(-24,48),At(0,48),At(24,48),At(52,48),At(56,18),At(54,0),At(8,16),At(-24,-16),At(-14,-2),At(0,-34),At(0,-58),At(0,-80),At(0,-102),At(0,-125),At(0,-132),At(-13,-144),At(0,-151),At(0,-151,19),At(6,-148,19)};
        var recovery=hero.GetComponent<W4FallRecovery>();
        int jumps=0;
        foreach(var spot in spots){
            var path=new NavMeshPath();
            if(!NavMesh.SamplePosition(spot,out var nav,5,-1)||!NavMesh.CalculatePath(spot.y>10?At(0,-151,19):At(-20,-62),nav.position,-1,path)||path.status!=NavMeshPathStatus.PathComplete){
                Test(false,"无法到达 "+spot);continue;
            }
            Place(nav.position,jumps==1?-90:spot.z< -100?180:0);yield return new WaitForSeconds(.38f);
            CaptureView("Street"+jumps);
            var before=hero.transform.position;float top=before.y;
            InputReader.debugJumpPulse=true;
            for(float t=0;t<1.3f;t+=Time.deltaTime){
                yield return null;top=Mathf.Max(top,hero.transform.position.y);
                if(t>.35f&&cc.isGrounded)break;
            }
            var end=hero.transform.position;
            Test(top-before.y>.4f&&cc.isGrounded&&end.y> -4f&&Vector3.Distance(end,nav.position)<1.5f,"跳跃 "+nav.position+" 高差 "+(top-before.y).ToString("F2")+" 落点 "+end);
            jumps++;
        }
        Test(recovery!=null&&recovery.Recoveries==0,"无跌落复位");
        var mob=FindObjectsOfType<NeonInfectedMotion>().FirstOrDefault();
        Test(mob&&mob.actor&&mob.actor.runtimeAnimatorController,"动态敌人骨骼与动画");
        if(mob){mob.GetComponentInParent<Monster>().TakeDamage(9999);yield return new WaitForSeconds(.25f);Test(mob.actor.GetCurrentAnimatorStateInfo(0).IsName("Death"),"怪物死亡");}
        Place(At(0,-151),180);yield return new WaitForSeconds(.4f);
        Test(CheckpointSystem.Capture("南港落点")&&CheckpointSystem.Load(),"读取大厅存档");
        yield return new WaitForSecondsRealtime(2);
        while(SceneLoader.IsLoading||CheckpointSystem.Restoring)yield return null;
        hero=FindObjectOfType<ThirdPersonController>();
        Test(hero&&Vector3.Distance(hero.transform.position,At(0,-151))<1&&SaveSystem.Data.neonScavengeMask==28,"大厅原位恢复和补给进度");
        Debug.Log("[City] DONE jumps="+jumps+" failures="+failures);
        Finish(failures==0?0:1);
    }
}
