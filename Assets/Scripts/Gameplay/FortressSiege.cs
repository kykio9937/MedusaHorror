using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using MedusaHorror.Core;
using MedusaHorror.UI;
using UnityEngine.UI;
namespace MedusaHorror.Gameplay
{
    public sealed class FortressSiege:MonoBehaviour
    {
        public static FortressSiege Instance{get;private set;}
        public Vector3 center=new Vector3(1086,110,1088);
        public float radius=130,shieldMaximum=3600;
        readonly List<Monster> enemies=new List<Monster>();
        GameObject shield,core,hudRoot,ruins;Text hud;Material shieldMaterial;float impact,timer=15,saveTimer;int spawnedWave=-1;bool announced;
        public bool Fighting=>SaveSystem.Data.fortressOutcome==1;
        public float Shield=>SaveSystem.Data.fortressShield;
        public static bool TransitUnlocked=>SaveSystem.Data.fortressOutcome==2||SaveSystem.Data.fortressOutcome==4;
        void Awake(){Instance=this;}
        void Start()
        {
            core=GameObject.Find("RealisticFortress_Core");CreateShield();ApplyWorldState();
            if(Fighting)spawnedWave=SaveSystem.Data.fortressWave-1;
            var canvas=W2ChoicePanel.Canvas(transform,"SiegeHUD");canvas.GetComponent<Canvas>().sortingOrder=114;
            hud=W2ChoicePanel.Label(canvas,"",new Vector2(0,-75),new Vector2(650,84),23);hud.alignment=TextAnchor.MiddleCenter;hud.rectTransform.anchorMin=hud.rectTransform.anchorMax=new Vector2(.5f,1);hudRoot=canvas.gameObject;
            if(SaveSystem.Data.fortressOutcome>=3&&!CheckpointSystem.Restoring)Evacuate();
        }
        void OnDestroy(){if(Instance==this)Instance=null;if(shieldMaterial!=null)Destroy(shieldMaterial);if(shield!=null)Destroy(shield);if(ruins!=null)Destroy(ruins);}
        void CreateShield()
        {
            shield=GameObject.CreatePrimitive(PrimitiveType.Sphere);shield.name="堡垒保护罩";shield.transform.position=center;shield.transform.localScale=new Vector3(radius*2,100,radius*2);Destroy(shield.GetComponent<Collider>());
            shieldMaterial=new Material(Shader.Find("Medusa/FortressShield"));shieldMaterial.color=new Color(.12f,.65f,1,.27f);shield.GetComponent<Renderer>().sharedMaterial=shieldMaterial;shield.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void ApplyWorldState()
        {
            bool destroyed=SaveSystem.Data.fortressOutcome>=3;
            if(destroyed&&ruins==null)CreateRuins();
            if(core!=null)core.SetActive(!destroyed);if(shield!=null)shield.SetActive(!destroyed);
            foreach(var p in FindObjectsOfType<WorldTravelPoint>())p.gameObject.SetActive(!destroyed);
            var captain=FindObjectOfType<GuardCaptain>();if(captain!=null)captain.gameObject.SetActive(!destroyed);
            foreach(string root in new[]{"W2Residents","DoorThresholdLandings"}){var go=GameObject.Find(root);if(go!=null)go.SetActive(!destroyed);}
            var services=GameObject.Find("SiegeCampaignServices");if(services!=null)foreach(Transform child in services.transform)if(child.name=="堡垒补给商人"||child.name.Contains("城墙登高梯"))child.gameObject.SetActive(!destroyed);
        }
        void CreateRuins()
        {
            if(core==null)return;ruins=new GameObject("失守堡垒残垣");var sources=core.GetComponentsInChildren<MeshFilter>(true);int made=0;
            for(int i=0;i<sources.Length&&made<48;i++)
            {
                var source=sources[i];var renderer=source.GetComponent<MeshRenderer>();
                if(source.sharedMesh==null||renderer==null||renderer.bounds.size.magnitude<1||renderer.bounds.size.magnitude>12||!source.name.ToLowerInvariant().Contains("brick"))continue;
                float angle=made*2.39996f;Vector3 position=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(12+made%5*8);
                position.y=105.8f;foreach(var terrain in Terrain.activeTerrains){var local=position-terrain.transform.position;var size=terrain.terrainData.size;if(local.x>=0&&local.z>=0&&local.x<=size.x&&local.z<=size.z){position.y=terrain.SampleHeight(position)+terrain.transform.position.y;break;}}
                var piece=new GameObject("坍塌石材_"+made);piece.transform.SetParent(ruins.transform,false);piece.transform.position=position+Vector3.up*.7f;piece.transform.rotation=Quaternion.Euler(65+made%4*12,made*47,25);piece.transform.localScale=source.transform.lossyScale*.55f;piece.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;piece.AddComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;made++;
            }
        }
        void Update()
        {
            impact=Mathf.MoveTowards(impact,0,Time.deltaTime*2);if(shieldMaterial!=null)shieldMaterial.SetFloat("_Impact",impact);
            var d=SaveSystem.Data;if(d.fortressOutcome==0&&Progression.Level>=15&&!MedusaHorror.Player.InputReader.blocked)
            {
                if(!announced){announced=true;StoryBanner.Show("城外警报","怪物正向护罩集结！可上城墙射击，也可从城门出击。击退三波进攻及首领，守住传送装置。",12);}
                timer-=Time.deltaTime;if(timer<=0)Begin();
            }
            bool preparing=announced && d.fortressOutcome==0;
            if(hudRoot!=null)hudRoot.SetActive(preparing||Fighting||d.fortressOutcome==3);
            if(hud!=null)
            {
                hud.color=Fighting && Shield<=shieldMaximum*.25f?new Color(1,.45f,.35f):Color.white;
                if(preparing)hud.text="城外警报   ·   "+Mathf.CeilToInt(timer)+" 秒后接敌";
                else if(Fighting && enemies.Count==0 && spawnedWave>=0)
                    hud.text="护罩 "+Mathf.CeilToInt(Shield)+" / "+shieldMaximum+"   ·   "+(spawnedWave==2?"战场确认":"下一波")+"   "+Mathf.CeilToInt(timer)+" 秒";
                else hud.text=Fighting?"堡垒护罩 "+Mathf.CeilToInt(Shield)+" / "+shieldMaximum+"  ·  第 "+Mathf.Clamp(spawnedWave+1,1,3)+" / 3 波\n剩余敌人 "+enemies.Count+" · 城墙远程 / 城外近战":"村庄撤离计划 · 回收组件 "+CountBits(d.rebuildSalvageMask)+" / 3\n药箱、北端终端、南端餐馆 → 村庄传送装配台";
            }
            if(MedusaHorror.Player.InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning))return;
            if(!Fighting)return;
            enemies.RemoveAll(m=>m==null||m.IsDead);
            if(enemies.Count==0){timer-=Time.deltaTime;if(timer<=0){if(spawnedWave>=2)Win();else SpawnWave(spawnedWave+1);}}
            if((saveTimer+=Time.deltaTime)>5){saveTimer=0;SaveSystem.Save();}
        }
        public void Begin()
        {
            if(SaveSystem.Data.fortressOutcome!=0||Progression.Level<15)return;SaveSystem.Data.fortressOutcome=1;SaveSystem.Data.fortressShield=shieldMaximum;SaveSystem.Data.fortressWave=0;timer=1;SaveSystem.Save();
        }
        void SpawnWave(int wave)
        {
            int count=5+wave*3;
            int total=count+(wave==2?1:0);
            var points=new Vector3[total];
            // 整波落点全部可用后才推进波次，防止空波胜利。
            for(int i=0;i<total;i++)
            {
                bool found=false;
                for(int n=0;n<12;n++)
                {
                    float angle=(30+i*300f/total+n*29)*Mathf.Deg2Rad;
                    var desired=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(radius+18);
                    desired.y=105;
                    if(!NavMesh.SamplePosition(desired,out var hit,35,NavMesh.AllAreas))continue;
                    points[i]=hit.position;
                    found=true;
                    break;
                }
                if(found)continue;
                timer=5;
                LootToast.Show("敌军集结点不可用，5秒后重试本波");
                return;
            }
            spawnedWave=wave;SaveSystem.Data.fortressWave=wave;
            for(int i=0;i<total;i++)SpawnEnemy(i<count&&i%3==0,i==count,points[i]);
            timer=8;StoryBanner.Show("护罩防卫 · 第 "+(wave+1)+" / 3 波",wave==2?"裂隙首领已抵达！优先阻止首领摧毁护罩。":"远程敌人正在攻击护罩，近战敌人向城门集结。",5);SaveSystem.Save();
        }
        void SpawnEnemy(bool ranged,bool boss,Vector3 position)
        {
            var go=new GameObject(boss?"裂隙巨兽":ranged?"腐蚀投射者":"攻城袭击者");go.SetActive(false);go.transform.position=position;
            var model=Resources.Load<GameObject>(boss?"Siege/Golem":ranged?"Siege/EvilMage":"Siege/Orc");if(model!=null)Instantiate(model,go.transform,false);
            var m=go.AddComponent<Monster>();m.enabled=false;m.kind=boss?Monster.Kind.Brute:ranged?Monster.Kind.Spitter:Monster.Kind.Stalker;m.maxHealth=boss?900:ranged?100:140;m.displayName=go.name;m.xpReward=boss?180:25;m.coinReward=boss?100:12;
            var collider=go.AddComponent<CapsuleCollider>();collider.center=Vector3.up;collider.height=2;collider.radius=boss?1:.5f;collider.isTrigger=true;
            var ai=go.AddComponent<SiegeEnemy>();ai.siege=this;ai.ranged=ranged;ai.boss=boss;go.SetActive(true);enemies.Add(m);
        }
        public void HitShield(float damage)
        {
            if(!Fighting||damage<=0)return;impact=.7f;SaveSystem.Data.fortressShield=Mathf.Max(0,Shield-damage);if(Shield<=0)Lose();
        }
        public void Win()
        {
            if(!Fighting)return;var d=SaveSystem.Data;d.fortressOutcome=2;
            if(!d.fortressRewardClaimed){d.fortressRewardClaimed=true;Wallet.Add(700);Progression.AddXp(600);Inventory.Add("supply_medkit","急救包",3,"恢复45生命","消耗");}
            SaveSystem.Save();StoryBanner.Show("堡垒守住了","队长授予远行许可：交通门提前开放。获得700信用点、600经验和3份急救包。",12);
        }
        public void Lose()
        {
            if(!Fighting)return;var d=SaveSystem.Data;d.fortressOutcome=3;d.wanderer=true;d.health=Mathf.Clamp(d.health,40,85);d.rebuildSalvageMask=0;
            foreach(var enemy in enemies)if(enemy!=null)Destroy(enemy.gameObject);enemies.Clear();
            Evacuate();
            ApplyWorldState();SaveSystem.Save();StoryBanner.Show("护罩崩溃 · 堡垒失守","守军掩护你撤到村庄。失去补给保障后成为流浪者：生命上限85、攻击-15%、移速-10%。收集村庄三处残存组件，重建传送门。",15);
        }
        static int CountBits(int n){int count=0;while(n>0){count+=n&1;n>>=1;}return count;}
        void Evacuate(){var player=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();if(player==null)return;var cc=player.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;player.transform.position=new Vector3(1207.8f,104.4f,1225.2f);cc.enabled=enabled;}
    }
    public sealed class SiegeEnemy:MonoBehaviour
    {
        public FortressSiege siege;public bool ranged,boss;Monster health;NavMeshAgent agent;float nextAttack;
        void Start(){health=GetComponent<Monster>();agent=GetComponent<NavMeshAgent>();agent.speed=boss?1.8f:2.8f;agent.stoppingDistance=1.8f;}
        void Update()
        {
            if(siege==null||!siege.Fighting||health.IsDead||MedusaHorror.Player.InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning)){if(agent!=null&&agent.isOnNavMesh)agent.isStopped=true;return;}
            var player=PlayerRef.Transform;var radial=transform.position-siege.center;radial.y=0;float distance=radial.magnitude;
            bool fightPlayer=player!=null&&Vector3.Distance(transform.position,player.position)<(ranged?32:5)&&(ranged||Mathf.Abs(player.position.y-transform.position.y)<3);
            if(fightPlayer){var sightLine=player.position+Vector3.up-(transform.position+Vector3.up);foreach(var h in Physics.RaycastAll(transform.position+Vector3.up,sightLine.normalized,sightLine.magnitude,~0,QueryTriggerInteraction.Ignore))if(!h.transform.IsChildOf(transform)&&!h.transform.IsChildOf(player)){fightPlayer=false;break;}}
            var target=fightPlayer?player.position:siege.center+radial.normalized*(siege.radius-1);target.y=transform.position.y;
            if(agent.isOnNavMesh){agent.isStopped=false;agent.SetDestination(target);}
            var direction=target-transform.position;direction.y=0;if(direction.sqrMagnitude>.1f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*5);
            if(Time.time<nextAttack)return;
            if(fightPlayer&&Vector3.Distance(transform.position,player.position)<(ranged?32:3))
            {nextAttack=Time.time+(boss?2:1.7f);GetComponentInChildren<CreatureAnimation>()?.Attack();PlayerSurvival.Instance?.Damage(boss?22:ranged?8:12);if(ranged)Bolt(player.position+Vector3.up);}
            else if(distance<siege.radius+(ranged?24:3))
            {nextAttack=Time.time+(ranged?2.5f:2);GetComponentInChildren<CreatureAnimation>()?.Attack();siege.HitShield(boss?42:ranged?14:18);if(ranged)Bolt(target+Vector3.up*4);}
        }
        void Bolt(Vector3 target){var go=new GameObject("酸液投射");var line=go.AddComponent<LineRenderer>();line.positionCount=2;line.SetPositions(new[]{transform.position+Vector3.up,target});line.startWidth=.12f;line.endWidth=.04f;line.sharedMaterial=BoltMaterial;line.startColor=line.endColor=Color.green;Destroy(go,.25f);}
        static Material boltMaterial;static Material BoltMaterial=>boltMaterial!=null?boltMaterial:boltMaterial=new Material(Shader.Find("Sprites/Default"));
    }
}
