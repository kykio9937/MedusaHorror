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
        if(Time.realtimeSinceStartup-started>720){Debug.LogError("[City] timeout");Finish(2);}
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
    bool Reached(Vector3 destination)
    {
        var offset = hero.transform.position - destination;
        return cc.isGrounded && Mathf.Abs(offset.y) < .8f && new Vector2(offset.x, offset.z).sqrMagnitude < .25f;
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
        Test(Reached(dest),"步行 "+dest+" 实际 "+hero.transform.position);
    }
    IEnumerator WalkTo(Vector3 destination)
    {
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(hero.transform.position, out var from, 1.5f, NavMesh.AllAreas)
            || !NavMesh.SamplePosition(destination, out var to, 1.5f, NavMesh.AllAreas)
            || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
            || path.status != NavMeshPathStatus.PathComplete)
        {
            Test(false, "道路导航不可达 " + hero.transform.position + " → " + destination);
            yield break;
        }

        var previous = hero.transform.position;
        foreach (var corner in path.corners.Skip(1))
        {
            int segments = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(previous, corner) / 12));
            for (int i = 1; i <= segments; i++)
            {
                var point = Vector3.Lerp(previous, corner, (float)i / segments);
                yield return Step(point);
                if (!Reached(point)) yield break;
            }
            previous = corner;
        }
    }

    void AdvanceDialogue()
    {
        for (int i = 0; i < 20 && DialogueSystem.IsOpen; i++)
            DialogueSystem.Ensure().DebugAdvance();
    }

    IEnumerator FaceTenant(NpcQuestGiver tenant)
    {
        var delta = tenant.transform.position - hero.transform.position;
        delta.y = 0;
        if (delta.magnitude > 1.65f)
            yield return Step(hero.transform.position + delta.normalized * (delta.magnitude - 1.65f));
        delta = tenant.transform.position - hero.transform.position;
        hero.SetYaw(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
        yield return new WaitForSeconds(.2f);
    }

    bool TestApartmentCheckpoint()
    {
        bool saved = CheckpointSystem.Description.Contains("公寓休息");
        Test(saved,"7B 床铺建立可读检查点");
        return saved && CheckpointSystem.Load();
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
        int grantBalance = Wallet.Coins;
        Test(!NeonExperience.MainComplete && city.MainTarget == city.Points.First(p => p.id == 6).transform,
            "新档主线先指向西市");
        InputReader.debugRun = true;
        foreach (var point in city.Points.Where(p => p.id >= 6).OrderBy(p => p.id))
        {
            var position = point.transform.position;
            yield return WalkTo(position - Vector3.forward * 1.6f);
            hero.SetYaw(0);
            yield return new WaitForSeconds(.2f);
            yield return Press();
            Test(!point.HasSupply, "走到补给点并按 F · " + point.label);
        }
        InputReader.debugRun = false;
        var house=FindObjectOfType<HousePurchase>();
        Test(NeonExperience.ExplorationDone && SaveSystem.Data.neonHousingGrantReceived
            && Wallet.Coins == grantBalance + NeonExperience.HousingGrant && city.MainTarget == house.transform,
            "三处探索后置业补助到账，目标切到 7B");
        InputReader.debugRun = true;
        yield return WalkTo(At(54,0));
        yield return WalkTo(At(54,-48));
        yield return WalkTo(At(-20,-62));
        InputReader.debugRun = false;
        yield return WalkTo(At(-28,-56.45f));
        yield return Step(At(-28,-56.45f));
        hero.SetYaw(-90);yield return new WaitForSeconds(.35f);yield return Press();
        Test(!house.door.Locked && NeonExperience.MainComplete && city.MainTarget == null,
            "购买公寓，W4 主线完成");
        yield return Step(At(-28,-58));hero.SetYaw(-90);yield return new WaitForSeconds(.35f);yield return Press();
        Test(house.door.IsOpen,"开门");
        yield return Step(At(-31.2f,-58));yield return Step(At(-32.95f,-58));
        hero.SetYaw(-90);yield return new WaitForSeconds(.4f);
        CaptureView("House");
        var travel=FindObjectOfType<FastTravelPoint>();
        yield return Press();
        Test(travel&&travel.IsOpen&&travel.TargetCount>0,"公寓接驳终端");
        if(travel&&travel.IsOpen)travel.Close();
        yield return new WaitForSeconds(.4f);
        var bed = FindObjectOfType<HouseSavePoint>();
        var storage = FindObjectOfType<HouseStorage>();
        var furnitureShops = FindObjectsOfType<FurnitureShop>();
        var tenant = FindObjectsOfType<NpcQuestGiver>().FirstOrDefault(n => n.def.id == "w4_home_light");
        Test(bed && storage && tenant && furnitureShops.Length == 2,"7B 床、储物箱、租客和两处家具");
        if (storage)
        {
            int before = SaveSystem.Data.houseStorage;
            int cash = Wallet.Coins;
            storage.Interact();
            Test(SaveSystem.Data.houseStorage == before + storage.step && Wallet.Coins == cash - storage.step,"7B 储物箱存入");
            InputReader.debugRun = true;
            yield return null;
            yield return null;
            storage.Interact();
            InputReader.debugRun = false;
            Test(SaveSystem.Data.houseStorage == before && Wallet.Coins == cash,"7B 储物箱取出");
        }
        foreach (var item in furnitureShops)
        {
            int cash = Wallet.Coins;
            item.Interact();
            item.Interact();
            Test(SaveSystem.Data.furniture.Contains(item.furnitureId) && Wallet.Coins == cash - Pricing.Apply(item.price)
                && item.furnitureObject && item.furnitureObject.activeSelf,"7B 家具购买与防重复 " + item.furnitureName);
        }
        if (tenant)
        {
            yield return FaceTenant(tenant);
            yield return Press();
            Test(DialogueSystem.IsOpen,"7B 走近租客按 F 对话");
            AdvanceDialogue();
            Test(!QuestSystem.Accepted(tenant.def.id),"租客任务需再次确认");
            yield return Press();
            Test(QuestSystem.Accepted(tenant.def.id),"7B 可选租客任务接取");
            foreach (var part in FindObjectsOfType<QuestPickup>().Where(p => p.itemTag == tenant.def.targetTag))
            {
                var delta = part.transform.position - hero.transform.position;
                delta.y = 0;
                yield return Step(hero.transform.position + delta.normalized * Mathf.Max(0, delta.magnitude - 1.2f));
            }
            Test(QuestSystem.Ready(tenant.def.id), "7B 零件在接单前后拾取均可计入");
            yield return FaceTenant(tenant);
            int cash = Wallet.Coins;
            yield return Press();
            AdvanceDialogue();
            Test(QuestSystem.Claimed(tenant.def.id) && Wallet.Coins == cash + tenant.def.rewardCoins,
                "7B 租客交付并结算报酬");
        }
        if (bed)
        {
            var savedPosition = hero.transform.position;
            bed.Interact();
            if (TestApartmentCheckpoint())
            {
                yield return new WaitForSecondsRealtime(2);
                while (SceneLoader.IsLoading || CheckpointSystem.Restoring) yield return null;
                hero = FindObjectOfType<ThirdPersonController>();
                cc = hero.GetComponent<CharacterController>();
                house = FindObjectOfType<HousePurchase>();
                city = NeonExperience.Instance;
                Test(Vector3.Distance(hero.transform.position,savedPosition)<.65f && house && !house.door.Locked
                    && SaveSystem.Data.furniture.Contains("sofa") && SaveSystem.Data.furniture.Contains("shelf"),
                    "7B 原位读档，购房和家具记录保留");
                if (house && !house.door.IsOpen)
                {
                    yield return Step(At(-29.8f,-58,1.13f));
                    hero.SetYaw(90);
                    yield return Press();
                    Test(house.door.IsOpen,"7B 读档后可从室内开门");
                }
            }
        }
        yield return Step(At(-28,-58));
        foreach (var point in new[]{At(-28,-56.45f),At(-20,-62),At(0,-87),At(0,-103),At(0,-132)}) yield return WalkTo(point);
        yield return WalkTo(At(0,-151));
        Test(Vector3.Distance(hero.transform.position,At(0,-151))<1,"7B 到南港连续步行，无重定位");
        if (System.Environment.GetCommandLineArgs().Contains("-cityMainOnly"))
        {
            Test(NeonExperience.MainComplete && SaveSystem.Data.neonHousingGrantReceived
                && FindObjectsOfType<Monster>().Length == 0, "重载保留购房与走访进度，城区无怪物");
            Debug.Log("[City] DONE main route failures=" + failures);
            Finish(failures == 0 ? 0 : 1);
            yield break;
        }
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
            for(int j=leg.Length-2;j>=0;j--)yield return Step(leg[j]);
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
        Test(FindObjectsOfType<Monster>().Length==0,"街区探索期间没有怪物");
        city.Interact(0,true);
        AdvanceDialogue();
        Test(SaveSystem.Data.neonContractAccepted,"可选调查接取");
        city.Interact(1);
        city.Interact(2);
        Test(NeonExperience.ReadyToClaim&&FindObjectsOfType<Monster>().Length==0,"两份记录读完即可交付，城区无怪物");
        SaveSystem.Data.neonGuardMask=1;
        int rewardBalance=Wallet.Coins;
        city.Interact(0,true);
        AdvanceDialogue();
        Test(SaveSystem.Data.neonContractClaimed&&Wallet.Coins==rewardBalance+600,"旧击杀进度兼容，调查发放报酬");
        city.Interact(0,true);
        AdvanceDialogue();
        Test(Wallet.Coins==rewardBalance+600,"重复交付不发奖");
        Place(At(0,-151),180);yield return new WaitForSeconds(.4f);
        Test(CheckpointSystem.Capture("南港落点")&&CheckpointSystem.Load(),"读取大厅存档");
        yield return new WaitForSecondsRealtime(2);
        while(SceneLoader.IsLoading||CheckpointSystem.Restoring)yield return null;
        hero=FindObjectOfType<ThirdPersonController>();
        Test(hero&&Vector3.Distance(hero.transform.position,At(0,-151))<1&&SaveSystem.Data.neonScavengeMask==28,"大厅原位恢复和补给进度");
        Test(NeonExperience.MainComplete && SaveSystem.Data.neonContractClaimed&&FindObjectsOfType<Monster>().Length==0,"重载保留委托状态且城区无怪物");
        Debug.Log("[City] DONE jumps="+jumps+" failures="+failures);
        Finish(failures==0?0:1);
    }
}
