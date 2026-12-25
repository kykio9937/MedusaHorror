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
        static readonly string[] LaneNames={"北门主攻线","东侧护罩线","北门决战线"};
        static readonly string[] LaneObjectives={"登上北城墙，优先压制远程敌人","前往东侧护罩节点，阻止酸液投射","守住北门内外，躲避裂隙巨兽的震荡"};
        static readonly Vector3[] LaneDirections={new Vector3(.62f,0,.78f),Vector3.right,new Vector3(.62f,0,.78f)};
        int activeLane=-1;
        GameObject shield,core,hudRoot,ruins;Text hud;Material shieldMaterial;float impact,timer=15,saveTimer;int spawnedWave=-1;bool announced;
        Monster riftBoss;
        bool stationsCreated;
        readonly List<ShieldRepairStation> repairStations = new List<ShieldRepairStation>();
        GuardCaptain captain;
        int pendingBossWave = -1;
        float supportCooldown;
        public Transform DirectionMarker { get; private set; }
        public bool Fighting=>SaveSystem.Data.fortressOutcome==1;
        public bool Preparing=>SaveSystem.Data.siegePreparing && SaveSystem.Data.fortressOutcome==0;
        public bool CanPrepare=>SaveSystem.Data.fortressOutcome==0 && Progression.Level>=15 && !SaveSystem.Data.siegePreparing;
        public float ShieldCapacity => SaveSystem.Data.siegeStartShield > 0 ? SaveSystem.Data.siegeStartShield : Mathf.Max(shieldMaximum, SaveSystem.Data.fortressShield);
        public int UpcomingLane => Fighting && enemies.Count == 0 && spawnedWave < 2 && TrailSite.Ready(2)
            ? Mathf.Max(0, spawnedWave + 1) : -1;
        public float Shield=>SaveSystem.Data.fortressShield;
        public static bool TransitUnlocked=>SaveSystem.Data.fortressOutcome==2||SaveSystem.Data.fortressOutcome==4;
        void Awake(){Instance=this;}
        void Start()
        {
            core=GameObject.Find("RealisticFortress_Core");
            captain = FindObjectOfType<GuardCaptain>();
            CreateShield();
            DirectionMarker = new GameObject("攻城方向").transform;
            DirectionMarker.SetParent(transform, false);
            ApplyWorldState();
            var data = SaveSystem.Data;
            if (Preparing) timer = Mathf.Clamp(data.siegeSeconds, 0, 90);
            if (Fighting)
            {
                spawnedWave = data.fortressWave - 1;
                timer = 1;
                if (data.siegeStartShield <= 0) data.siegeStartShield = ShieldCapacity;
            }
            var canvas=W2ChoicePanel.Canvas(transform,"SiegeHUD");canvas.GetComponent<Canvas>().sortingOrder=114;
            hud=W2ChoicePanel.Label(canvas,"",new Vector2(0,-88),new Vector2(780,110),22);hud.alignment=TextAnchor.MiddleCenter;hud.rectTransform.anchorMin=hud.rectTransform.anchorMax=new Vector2(.5f,1);hudRoot=canvas.gameObject;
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
            if (destroyed && captain)
            {
                var safe = VillageTrail.Safe + new Vector3(-3, 0, 1);
                if (NavMesh.SamplePosition(safe, out var floor, 4, NavMesh.AllAreas))
                    captain.transform.position = floor.position;
                else captain.transform.position = safe;
                captain.transform.rotation = Quaternion.LookRotation(VillageTrail.Safe - safe);
            }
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
            if (!stationsCreated) { CreateRepairStations(); stationsCreated = true; }
            impact=Mathf.MoveTowards(impact,0,Time.deltaTime*2);if(shieldMaterial!=null)shieldMaterial.SetFloat("_Impact",impact);
            var d=SaveSystem.Data;if(Preparing&&!MedusaHorror.Player.InputReader.blocked)
            {
                if(!announced){announced=true;StoryBanner.Show("紧急召回","通讯塔侦测到怪物集结。请补充物资并前往北城门。",12);}
                timer=Mathf.Max(0,timer-Time.deltaTime);
                d.siegeSeconds=timer;
                if ((saveTimer += Time.deltaTime) >= 5) { saveTimer = 0; SaveSystem.Save(); }
                if(timer<=0)Begin();
            }
            if (DirectionMarker)
            {
                int direction = UpcomingLane >= 0 ? UpcomingLane : activeLane;
                DirectionMarker.gameObject.SetActive(Fighting && direction >= 0);
                if (direction >= 0) DirectionMarker.position = LaneTarget(direction);
            }
            bool preparing=Preparing;
            if(hudRoot!=null)hudRoot.SetActive(preparing||Fighting||d.fortressOutcome==3);
            if(hud!=null)
            {
                hud.color=Fighting && Shield<=ShieldCapacity*.25f?new Color(1,.45f,.35f):Color.white;
                if(preparing)hud.text="战前准备   ·   "+Mathf.CeilToInt(timer)+" 秒后接敌\n"+TrailSite.PreparationSummary+" · 请前往北城门";
                else if(Fighting && enemies.Count==0 && spawnedWave>=0)
                    hud.text="护罩 "+Mathf.CeilToInt(Shield)+" / "+ShieldCapacity+"   ·   "+(spawnedWave==2?"战场确认":"下一波")+"   "+Mathf.CeilToInt(timer)+" 秒"+(TrailSite.Ready(2)&&spawnedWave<2?" · "+LaneNames[spawnedWave+1]:"");
                else hud.text=Fighting?"堡垒护罩 "+Mathf.CeilToInt(Shield)+" / "+ShieldCapacity+"  ·  第 "+Mathf.Clamp(spawnedWave+1,1,3)+" / 3 波\n防线："+(activeLane>=0?LaneNames[activeLane]:"集结中")+" · 剩余敌人 "+enemies.Count+"\n目标："+(activeLane>=0?LaneObjectives[activeLane]:"准备防守")+(riftBoss && !riftBoss.IsDead?"\n裂隙巨兽 "+Mathf.CeilToInt(riftBoss.Health)+" / "+riftBoss.maxHealth:""):
                    "村庄撤离计划 · 回收组件 "+CountBits(d.rebuildSalvageMask)+" / 3\n药箱、北端终端、南端餐馆 → 村庄传送装配台";
            }
            if(MedusaHorror.Player.InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning))return;
            foreach (var station in repairStations)
                station.ShowGuard(TrailSite.Ready(5) && d.fortressOutcome > 0 && d.fortressOutcome < 3);
            if(!Fighting)return;
            enemies.RemoveAll(m=>m==null||m.IsDead);
            if (riftBoss && !riftBoss.IsDead) d.siegeBossHealth = riftBoss.Health;
            UpdateSupport();
            if(!Fighting)return;
            if(enemies.Count==0){timer-=Time.deltaTime;if(timer<=0){if(spawnedWave>=2)Win();else SpawnWave(spawnedWave+1);}}
            if((saveTimer+=Time.deltaTime)>5){saveTimer=0;SaveSystem.Save();}
        }
        public void Begin()
        {
            if(SaveSystem.Data.fortressOutcome!=0||!SaveSystem.Data.siegePreparing)return;SaveSystem.Data.siegePreparing=false;SaveSystem.Data.fortressOutcome=1;SaveSystem.Data.siegeStartShield=shieldMaximum+(TrailSite.Ready(3)?shieldMaximum/5:0);SaveSystem.Data.fortressShield=ShieldCapacity;SaveSystem.Data.fortressWave=0;timer=1;SaveSystem.Save();
        }
        public void Prepare(){if(!CanPrepare)return;SaveSystem.Data.siegePreparing=true;timer=TrailSite.Ready(1)?90:60;SaveSystem.Data.siegeSeconds=timer;SaveSystem.Save();StoryBanner.Show("战前准备","先检查外围设施并补充弹药，倒计时结束后北门接敌。",8);}
        void SpawnWave(int wave)
        {
            var data = SaveSystem.Data;
            if (wave == 2 && pendingBossWave != wave && data.siegeBossHealth != 0)
            {
                pendingBossWave = wave;
                timer = 4;
                StoryBanner.Show("北门预警 · 裂隙巨兽", "巨兽抬臂时会在地面标出震荡范围，看到红圈立刻撤出。", 4);
                return;
            }
            int count=5+wave*3-(wave==1&&TrailSite.Ready(4)?3:0);
            int total=count+(wave==2?1:0);
            var points=new Vector3[total];
            activeLane=Mathf.Clamp(wave,0,LaneDirections.Length-1);
            var lane=LaneDirections[activeLane].normalized;
            var tangent=new Vector3(-lane.z,0,lane.x);
            // 整波落点全部可用后才推进波次，防止空波胜利。
            for(int i=0;i<total;i++)
            {
                bool found=false;
                for(int n=0;n<12;n++)
                {
                    float side=((i-(total-1)*.5f)/(Mathf.Max(1,total-1)))*34f+n*3f;
                    var desired=center+lane*(radius+18+n*1.2f)+tangent*side;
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
            if (wave != data.fortressWave) data.siegeDefeatedMask = 0;
            spawnedWave=wave;
            data.fortressWave=wave;
            for (int i = 0; i < total; i++)
            {
                int bit = 1 << i;
                if ((data.siegeDefeatedMask & bit) != 0 || (i == count && data.siegeBossHealth == 0)) continue;
                SpawnEnemy(i<count&&i%3==0,i==count,points[i],activeLane,bit);
            }
            timer=8;StoryBanner.Show("护罩防卫 · "+LaneNames[activeLane],wave==2?"北门决战开始，裂隙首领正在带队突破。":"敌军从"+LaneNames[activeLane]+"接近，按提示前往该方向防守。",5);SaveSystem.Save();
        }
        public Vector3 LaneTarget(int lane)
        {
            var dir=LaneDirections[Mathf.Clamp(lane,0,LaneDirections.Length-1)].normalized;
            return center+dir*(radius-1);
        }
        void SpawnEnemy(bool ranged,bool boss,Vector3 position,int lane,int bit)
        {
            var go=new GameObject(boss?"裂隙巨兽":ranged?"腐蚀投射者":"攻城袭击者");go.SetActive(false);go.transform.position=position;
            var model=Resources.Load<GameObject>(boss?"Siege/Golem":ranged?"Siege/EvilMage":"Siege/Orc");if(model!=null)Instantiate(model,go.transform,false);
            var m=go.AddComponent<Monster>();m.enabled=false;m.kind=boss?Monster.Kind.Brute:ranged?Monster.Kind.Spitter:Monster.Kind.Stalker;m.maxHealth=boss?900:ranged?100:140;m.displayName=go.name;m.xpReward=boss?180:25;m.coinReward=boss?100:12;
            var collider=go.AddComponent<CapsuleCollider>();collider.center=Vector3.up;collider.height=2;collider.radius=boss?1:.5f;collider.isTrigger=true;
            var ai=go.AddComponent<SiegeEnemy>();ai.siege=this;ai.ranged=ranged;ai.boss=boss;ai.laneIndex=lane;go.SetActive(true);enemies.Add(m);
            if (boss)
            {
                riftBoss = m;
                if (SaveSystem.Data.siegeBossHealth > 0) m.RestoreHealth(SaveSystem.Data.siegeBossHealth);
            }
            m.Died += _ =>
            {
                SaveSystem.Data.siegeDefeatedMask |= bit;
                if (boss) SaveSystem.Data.siegeBossHealth = 0;
            };
        }
        public static string RatingName => SaveSystem.Data.siegeRating switch
        {
            4 => "S", 3 => "A", 2 => "B", 1 => "C", _ => "已守住"
        };

        void CreateRepairStations()
        {
            RuntimeAnimatorController idleController = null;
            if (captain)
                foreach (var animator in captain.GetComponentsInChildren<Animator>())
                    if (animator.runtimeAnimatorController && animator.isHuman) idleController = animator.runtimeAnimatorController;
            int index = 0;
            foreach (var ammo in System.Linq.Enumerable.OrderBy(FindObjectsOfType<WallAmmo>(), box => box.transform.position.x))
            {
                var node = new GameObject("护罩维修节点");
                node.transform.SetParent(ammo.transform.parent, true);
                node.transform.position = ammo.transform.position + ammo.transform.right * 1.6f - Vector3.up * .45f;
                var terminal = Resources.Load<GameObject>("Transit/RelayTerminal");
                if (terminal)
                {
                    var visual = Instantiate(terminal, node.transform, false);
                    foreach (var col in visual.GetComponentsInChildren<Collider>()) col.enabled = false;
                }
                var trigger = node.AddComponent<BoxCollider>();
                trigger.center = Vector3.up * .65f;
                trigger.size = new Vector3(1, 1.3f, 1);
                trigger.isTrigger = true;
                var station = node.AddComponent<ShieldRepairStation>();
                station.index = index++;
                station.CreateGuard(ammo.transform, idleController);
                repairStations.Add(station);
            }
        }

        public void RepairShield(int index)
        {
            var data = SaveSystem.Data;
            int bit = 1 << index;
            if (!Fighting) return;
            if ((data.shieldRepairMask & bit) != 0) { LootToast.Show("该节点的备用线路已用完。"); return; }
            if (ShieldCapacity - Shield < 150) { LootToast.Show("护罩仍然稳定，留着零件应急。"); return; }
            if (!Inventory.RemovePending("metal_parts", 3)) { LootToast.Show("维修需要3个金属零件，外围仓库可回收。"); return; }
            float restored = Mathf.Min(ShieldCapacity - Shield, ShieldCapacity * .18f);
            data.fortressShield += restored;
            data.shieldRepairMask |= bit;
            SaveSystem.Save();
            Inventory.Notify();
            LootToast.Show("护罩已恢复 " + Mathf.RoundToInt(restored) + " 点。");
        }

        void UpdateSupport()
        {
            if (!TrailSite.Ready(5) || enemies.Count == 0 || Time.time < supportCooldown) return;
            supportCooldown = Time.time + 3;
            foreach (var station in repairStations)
                station.Support(enemies);
        }

        public void HitShield(float damage)
        {
            if(!Fighting||damage<=0)return;impact=.7f;SaveSystem.Data.fortressShield=Mathf.Max(0,Shield-damage);if(Shield<=0)Lose();
        }
        public void Win()
        {
            if(!Fighting)return;var d=SaveSystem.Data;d.fortressOutcome=2;
            if (!d.fortressRewardClaimed)
            {
                float ratio = Shield / ShieldCapacity;
                d.siegeRating = ratio >= .8f ? 4 : ratio >= .55f ? 3 : ratio >= .25f ? 2 : 1;
                int credit = 300 + 100 * d.siegeRating;
                int xp = 200 + 100 * d.siegeRating;
                int kits = d.siegeRating >= 3 ? 3 : 2;
                d.fortressRewardClaimed = true;
                d.coins += credit;
                Inventory.AddPending("supply_medkit", "急救包", kits, "恢复45生命", "消耗");
                Progression.AddXp(xp);
                Inventory.Notify();
                Wallet.Notify();
                StoryBanner.Show("堡垒守住了 · " + RatingName, "交通门提前开放。获得 " + credit + " 信用点、" + xp + " 经验与 " + kits + " 份急救包。", 12);
            }
            else SaveSystem.Save();
        }
        public void Lose()
        {
            if(!Fighting)return;var d=SaveSystem.Data;d.fortressOutcome=3;d.wanderer=true;d.health=Mathf.Clamp(d.health,40,85);d.rebuildSalvageMask=0;
            foreach(var enemy in enemies)if(enemy!=null)Destroy(enemy.gameObject);enemies.Clear();
            Evacuate();
            ApplyWorldState();SaveSystem.Save();StoryBanner.Show("护罩崩溃 · 堡垒失守","守军掩护你撤到村庄。失去补给保障后成为流浪者：生命上限85、攻击-15%、移速-10%。收集村庄三处残存组件，重建传送门。",15);
        }
        static int CountBits(int n){int count=0;while(n>0){count+=n&1;n>>=1;}return count;}
        void Evacuate(){var player=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();if(player==null)return;var cc=player.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;player.transform.position=MedusaHorror.Gameplay.VillageTrail.Safe;cc.enabled=enabled;}
    }
    public sealed class SiegeEnemy:MonoBehaviour
    {
        public FortressSiege siege;public bool ranged,boss;public int laneIndex;Monster health;NavMeshAgent agent;float nextAttack;
        float chargeLeft;
        Vector3 strikePoint;
        bool strikeShield;
        LineRenderer warning;
        const float StrikeRadius = 5f;
        void Start(){health=GetComponent<Monster>();agent=GetComponent<NavMeshAgent>();agent.speed=boss?1.8f:2.8f;agent.stoppingDistance=1.8f;}
        void Update()
        {
            if(siege==null||!siege.Fighting||health.IsDead||MedusaHorror.Player.InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning)){if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.isStopped=true;if(health.IsDead && warning)warning.enabled=false;return;}
            if (chargeLeft > 0)
            {
                chargeLeft -= Time.deltaTime;
                if (chargeLeft <= 0)
                {
                    if (warning) warning.enabled = false;
                    if (strikeShield) siege.HitShield(85);
                    if (PlayerRef.Transform && InStrike(PlayerRef.Transform.position))
                        PlayerSurvival.Instance?.Damage(30);
                }
                return;
            }
            var player=PlayerRef.Transform;var radial=transform.position-siege.center;radial.y=0;float distance=radial.magnitude;
            bool fightPlayer=player!=null&&Vector3.Distance(transform.position,player.position)<(ranged?32:5)&&(ranged||Mathf.Abs(player.position.y-transform.position.y)<3);
            if(fightPlayer){var sightLine=player.position+Vector3.up-(transform.position+Vector3.up);foreach(var h in Physics.RaycastAll(transform.position+Vector3.up,sightLine.normalized,sightLine.magnitude,~0,QueryTriggerInteraction.Ignore))if(!h.transform.IsChildOf(transform)&&!h.transform.IsChildOf(player)){fightPlayer=false;break;}}
            var target=fightPlayer?player.position:siege.LaneTarget(laneIndex);target.y=transform.position.y;
            if(agent.isOnNavMesh){agent.isStopped=false;agent.SetDestination(target);}
            var direction=target-transform.position;direction.y=0;if(direction.sqrMagnitude>.1f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*5);
            if(Time.time<nextAttack)return;
            if(fightPlayer&&Vector3.Distance(transform.position,player.position)<(ranged?32:3))
            {if (boss) { Charge(player.position, false); return; }
             nextAttack=Time.time+1.7f;GetComponentInChildren<CreatureAnimation>()?.Attack();PlayerSurvival.Instance?.Damage(ranged?8:12);if(ranged)Bolt(player.position+Vector3.up);}
            else if(distance<siege.radius+(ranged?24:3))
            {if (boss) { Charge(transform.position, true); return; }
             nextAttack=Time.time+(ranged?2.5f:2);GetComponentInChildren<CreatureAnimation>()?.Attack();siege.HitShield(ranged?14:18);if(ranged)Bolt(target+Vector3.up*4);}
        }
        bool InStrike(Vector3 point)
        {
            var delta = point - strikePoint;
            return Mathf.Abs(delta.y) < 3 && new Vector2(delta.x, delta.z).sqrMagnitude <= StrikeRadius * StrikeRadius;
        }

        void Charge(Vector3 point, bool againstShield)
        {
            strikePoint = point;
            strikeShield = againstShield;
            chargeLeft = health.Health01 <= .45f ? 1.2f : 1.7f;
            nextAttack = Time.time + chargeLeft + (health.Health01 <= .45f ? 2.4f : 3.8f);
            if (agent.isOnNavMesh) agent.isStopped = true;
            GetComponentInChildren<CreatureAnimation>()?.Attack();
            if (!warning)
            {
                var ring = new GameObject("裂隙震荡预警");
                ring.transform.SetParent(transform, false);
                warning = ring.AddComponent<LineRenderer>();
                warning.sharedMaterial = BoltMaterial;
                warning.loop = true;
                warning.positionCount = 48;
                warning.startWidth = warning.endWidth = .16f;
                warning.startColor = warning.endColor = new Color(1, .16f, .1f);
            }
            for (int i = 0; i < warning.positionCount; i++)
            {
                float angle = i * 2 * Mathf.PI / warning.positionCount;
                var edge = point + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * StrikeRadius;
                if (Physics.Raycast(edge + Vector3.up * 2, Vector3.down, out var ground, 4, ~0, QueryTriggerInteraction.Ignore))
                    edge.y = ground.point.y;
                warning.SetPosition(i, edge + Vector3.up * .12f);
            }
            warning.enabled = true;
        }

        void Bolt(Vector3 target){var go=new GameObject("酸液投射");var line=go.AddComponent<LineRenderer>();line.positionCount=2;line.SetPositions(new[]{transform.position+Vector3.up,target});line.startWidth=.12f;line.endWidth=.04f;line.sharedMaterial=BoltMaterial;line.startColor=line.endColor=Color.green;Destroy(go,.25f);}
        static Material boltMaterial;internal static Material BoltMaterial=>boltMaterial!=null?boltMaterial:boltMaterial=new Material(Shader.Find("Sprites/Default"));
    }
}
