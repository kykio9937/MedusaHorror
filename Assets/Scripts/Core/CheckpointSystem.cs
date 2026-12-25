using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Player;
using MedusaHorror.Gameplay;
namespace MedusaHorror.Core
{
    [Serializable] public class CheckpointRecord
    {
        public int version=1;
        public int layoutRevision;
        public string scene, label, savedAt;
        public Vector3 position;
        public int facilityAccess;
        public float yaw, petrify;
        public string data;
        public string[] clues, exploration;
        public bool bossDefeated, keyGranted;
        public int gunAmmo,gunReserve,rifleAmmo,rifleReserve;
    }
    public static class CheckpointSystem
    {
        static CheckpointRecord _pending, demo;
        internal static void ResetSession() { _pending = demo = null; _restart = Duel = false; }
        internal static bool Duel;
        static bool _restart;
        public static bool Restoring => _pending!=null;
        static string PathFor(int slot)=>Path.Combine(Application.persistentDataPath,"checkpoint_slot"+slot+".json");
        public static string Description
        {
            get {var record=Read();return record==null?"暂无检查点":SceneLoader.DisplayName(record.scene)+" · "+record.label+" · "+record.savedAt;}
        }
        public static bool HasCheckpoint=>Read()!=null;
        static CheckpointRecord Read()
        {
            if(SaveSystem.DemoActive)return demo;
            foreach(var path in new[]{PathFor(SaveSystem.CurrentSlot),PathFor(SaveSystem.CurrentSlot)+".bak"})
            {
                try
                {
                    if(!File.Exists(path))continue;
                    var r=JsonUtility.FromJson<CheckpointRecord>(File.ReadAllText(path));
                    if(r!=null&&r.scene==CampaignRoute.Wild){r.scene=CampaignRoute.City;r.layoutRevision=-1;}
                    if(r!=null&&r.version==1&&!string.IsNullOrEmpty(r.data)&&Application.CanStreamedLevelBeLoaded(r.scene)&&JsonUtility.FromJson<SaveData>(r.data)!=null)return r;
                }catch{ }
            }
            return null;
        }
        public static bool Capture(string label)
        {
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();
            var petrify=player!=null?player.GetComponent<PlayerPetrify>():null;
            if(player==null||SceneLoader.IsLoading||Restoring||(petrify!=null&&petrify.Dead))return false;
            if(GameFlow.Instance!=null&&GameFlow.Instance.State==RunState.Failed)return false;
            var scene=SceneManager.GetActiveScene().name;
            var r=new CheckpointRecord{facilityAccess=IsolationRoute.Active?IsolationRoute.Active.Access:0,scene=scene,label=label,savedAt=DateTime.Now.ToString("MM-dd HH:mm"),position=player.transform.position,yaw=player.transform.eulerAngles.y,
                petrify=petrify!=null?petrify.Value:0,data=JsonUtility.ToJson(SaveSystem.Data),
                clues=scene==CampaignRoute.Trial?UnityEngine.Object.FindObjectsOfType<W1ObjectivePickup>(true).Where(p=>!p.gameObject.activeSelf).Select(p=>p.label).ToArray():new string[0],
                exploration=HospitalExploration.Found.ToArray(),bossDefeated=scene==CampaignRoute.Trial&&ExitPortal.BossDefeated};
            // 车厢运行时生成；读档回到有物理地面的站台，凭已保存车票继续，不恢复到空中。
            if(scene=="W4_NeonStreet")
                foreach(var lift in UnityEngine.Object.FindObjectsOfType<SkyportLift>())
                    if(lift.Moving)r.position=lift.Landing;
            if((scene==CampaignRoute.Station||scene=="W4_NeonStreet")&&TrainRide.Instance!=null&&TrainRide.Instance.Riding)
            {r.position=TrainRide.Instance.StationReturn;r.label="列车行程 · 返回站台后凭票继续";}
            var loadout=player.GetComponent<WeaponLoadout>();
            var layout=UnityEngine.Object.FindObjectOfType<FortressLayout>();if(layout!=null)r.layoutRevision=layout.revision;
            if(loadout!=null){if(loadout.gun!=null){r.gunAmmo=loadout.gun.AmmoInMagazine;r.gunReserve=loadout.gun.ReserveAmmo;}if(loadout.rifle!=null){r.rifleAmmo=loadout.rifle.AmmoInMagazine;r.rifleReserve=loadout.rifle.ReserveAmmo;}}
            r.keyGranted=ExitPortal.KeyGranted;
            if(SaveSystem.DemoActive){demo=r;return true;}
            string path=PathFor(SaveSystem.CurrentSlot),temp=path+".tmp";
            try
            {
                File.WriteAllText(temp,JsonUtility.ToJson(r,true));
                if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
                return true;
            }catch(Exception e){Debug.LogError("检查点保存失败："+e.Message);LootToast.Show("检查点保存失败，请检查磁盘空间与权限");return false;}
        }
        public static bool Load()
        {
            var record=Read();if(record==null){LootToast.Show("没有可读取的检查点");return false;}
            _pending=record;SaveSystem.RestoreSnapshot(record.data);
            SceneLoader.Load(record.scene,"读取检查点 · "+record.label);return true;
        }
        public static void ClearForSlot(int slot)
        {
            if(SaveSystem.DemoActive){demo=null;return;}
            foreach(var suffix in new[]{"",".bak",".tmp"}){var path=PathFor(slot)+suffix;if(File.Exists(path))File.Delete(path);}
        }
        public static void RequestRestart(){_pending=null;_restart=true;SaveSystem.Data.health=SaveSystem.Data.wanderer?85:100;SaveSystem.Data.hunger=100;SaveSystem.Data.thirst=100;}
        public static void RespawnAt(Vector3 position)
        {
            string scene=SceneManager.GetActiveScene().name;var layout=UnityEngine.Object.FindObjectOfType<FortressLayout>();
            _pending=new CheckpointRecord{facilityAccess=IsolationRoute.Active?IsolationRoute.Active.Access:0,scene=scene,label="据点复活",position=position,layoutRevision=layout!=null?layout.revision:0,data=JsonUtility.ToJson(SaveSystem.Data),
                clues=UnityEngine.Object.FindObjectsOfType<W1ObjectivePickup>(true).Where(p=>!p.gameObject.activeSelf).Select(p=>p.label).ToArray(),exploration=HospitalExploration.Found.ToArray(),keyGranted=ExitPortal.KeyGranted,bossDefeated=ExitPortal.BossDefeated};
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();var loadout=player!=null?player.GetComponent<WeaponLoadout>():null;
            if(loadout!=null){if(loadout.gun!=null){_pending.gunAmmo=loadout.gun.AmmoInMagazine;_pending.gunReserve=loadout.gun.ReserveAmmo;}if(loadout.rifle!=null){_pending.rifleAmmo=loadout.rifle.AmmoInMagazine;_pending.rifleReserve=loadout.rifle.ReserveAmmo;}}
            SceneLoader.Load(scene,"返回据点 · 遗失背包保留在原地");
        }
        public static void Attach()
        {
            var scene=SceneManager.GetActiveScene().name;
            if(scene=="MainMenu")return;
            if(UnityEngine.Object.FindObjectOfType<CheckpointRuntime>()==null)new GameObject("CheckpointRuntime").AddComponent<CheckpointRuntime>();
        }
        internal static bool ApplyPending()
        {
            if(Duel && SaveSystem.DemoActive && SceneManager.GetActiveScene().name==CampaignRoute.Trial)
            {
                Duel=false;
                var hero=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();
                var target=UnityEngine.Object.FindObjectOfType<MedusaBoss>();
                if(hero!=null && target!=null)
                {
                    foreach(var clue in UnityEngine.Object.FindObjectsOfType<W1ObjectivePickup>())clue.RestoreCollected();
                    var cc=hero.GetComponent<CharacterController>();
                    var pos=IsolationRoute.Active?IsolationRoute.Active.nodes[6].position:target.transform.position+Vector3.forward*10;
                    if(UnityEngine.AI.NavMesh.SamplePosition(pos,out var hit,3,UnityEngine.AI.NavMesh.AllAreas))
                        pos=hit.position+Vector3.up*.1f;
                    cc.enabled=false;
                    hero.transform.position=pos;
                    if(IsolationRoute.Active) IsolationRoute.Active.RestoreAccess(2);
                    Vector3 look=target.transform.position-pos;
                    look.y=0;
                    if(look.sqrMagnitude>.01f)hero.SetYaw(Quaternion.LookRotation(look).eulerAngles.y);
                    cc.enabled=true;
                }
            }
            if(_pending==null)return false;
            var r=_pending;_pending=null;
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();if(player==null)return false;
            var layout=UnityEngine.Object.FindObjectOfType<FortressLayout>();
            var restoredPosition=layout!=null?layout.ResolveCheckpoint(r.position,r.layoutRevision):r.position;
            if(r.scene=="W4_NeonStreet" && restoredPosition.z< -126)
            {
                // 旧版站台已后移。只迁移不再有可走地面的存档，并保留所在楼层。
                bool upper=restoredPosition.y>=16;
                if(!UnityEngine.AI.NavMesh.SamplePosition(restoredPosition,out var safe,1.6f,UnityEngine.AI.NavMesh.AllAreas)
                    || (safe.position.y>=16)!=upper || restoredPosition.y<0)
                {
                    var lift=UnityEngine.Object.FindObjectsOfType<SkyportLift>().FirstOrDefault(l=>l.upper==upper);
                    restoredPosition=lift?lift.Landing:new Vector3(0,1.2f,-132);
                }
            }
            if(IsolationRoute.Active){
                var route=IsolationRoute.Active;
                if(restoredPosition.x>240)restoredPosition=route.nodes[6].position;
                else if(restoredPosition.x>105)restoredPosition=route.nodes[3].position;
                else if(restoredPosition.y>4||restoredPosition.x< -15)restoredPosition=route.nodes[r.bossDefeated?6:0].position;
                route.RestoreAccess(r.facilityAccess>0?r.facilityAccess:restoredPosition.x>=46||r.bossDefeated?2:restoredPosition.x>=16?1:0);
            }
            var controller=player.GetComponent<CharacterController>();controller.enabled=false;player.transform.position=restoredPosition;player.SetYaw(r.yaw);controller.enabled=true;
            var pz=player.GetComponent<PlayerPetrify>();if(pz!=null)pz.value=pz.InTrial?Mathf.Clamp(r.petrify,0,pz.maxValue*0.65f):0;
            var loadout=player.GetComponent<WeaponLoadout>();if(loadout!=null){if(loadout.gun!=null)loadout.gun.RestoreAmmo(r.gunAmmo,r.gunReserve);if(loadout.rifle!=null)loadout.rifle.RestoreAmmo(r.rifleAmmo,r.rifleReserve);}
            if(r.scene==CampaignRoute.Trial)
            {
                foreach(var pickup in UnityEngine.Object.FindObjectsOfType<W1ObjectivePickup>())
                    if(r.clues!=null&&(r.clues.Contains(pickup.label)||r.clues.Contains(pickup.legacyLabel)))pickup.RestoreCollected();
                HospitalExploration.Restore(r.exploration);
                if(r.bossDefeated)
                {
                    var boss=UnityEngine.Object.FindObjectOfType<MedusaBoss>();if(boss!=null)
                    {
                        if(boss.arenaGate!=null)boss.arenaGate.OnBossDefeated();
                        if(r.keyGranted)
                        {
                            ExitPortal.GrantKey();
                            if(boss.arenaGate!=null)boss.arenaGate.OnKeyCollected();
                        }
                        else if(boss.loot!=null)
                        {
                            var loot=boss.loot;
                            BossKey.Spawn((loot.spawnAt!=null?loot.spawnAt.position:boss.transform.position)+loot.offset,loot.itemName,loot.glowColor,loot.gate);
                        }
                        boss.gameObject.SetActive(false);
                    }
                    ExitPortal.NotifyBossDefeated();
                }
            }
            LootToast.Show("已读取检查点 · "+r.label);return true;
        }
        internal static bool ConsumeRestart(){bool value=_restart;_restart=false;return value;}
    }
    public class CheckpointRuntime:MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            while(SceneLoader.IsLoading||TrialAwakening.Playing)yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            bool restored=CheckpointSystem.ApplyPending();
            if(!restored)CheckpointSystem.Capture(CheckpointSystem.ConsumeRestart()?"重新开始本关":"场景入口");
        }
    }
}
