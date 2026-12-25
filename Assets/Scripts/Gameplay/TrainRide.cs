using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.Player;

namespace MedusaHorror.Gameplay
{
    /// <summary>
    /// W3 列车：一节可以自由走动的科幻车厢，窗外是不断后退的霓虹城景与光轨。
    /// 车厢建在场景远处（不受站台几何影响），玩家从站台车门按 F 上车。
    /// </summary>
    public class TrainRide : MonoBehaviour
    {
        public static TrainRide Instance { get; private set; }

        [Header("尺寸")]
        public float length = 24f;
        public float width = 5.2f;
        public float height = 3.2f;

        [Header("行驶")]
        public float scrollSpeed = 0.22f;      // 背景贴图每秒滚动比例
        public float shakeAmount = 0.012f;
        public float rideDuration = 12f;       // 上车后多久到站
        public string nextScene = "W4_NeonStreet";

        [Header("落点")]
        public Vector3 boardPoint = new Vector3(0f, 0.15f, -2.4f);   // 相对车厢中心
        public Vector3 leavePoint = new Vector3(0f, 1.1f, 13.4f);

        public bool Riding { get; private set; }
        public Vector3 StationReturn { get; set; }

        Transform _cabin;
        Transform _sceneryRoot;
        Transform[] _poles;
        Transform[] _city;
        Transform[] _arches;
        Transform _player;

        Transform _passTrain;
        float _passZ;
        float _time;
        bool _built;
        float _rideTime;
        bool _arriving;
        bool _relayFault;
        Coroutine _arrivalRoutine;
        public bool RelayFault=>_relayFault;
        public float JourneyTime=>_rideTime;
        readonly System.Collections.Generic.List<Material> _ownedMaterials=new System.Collections.Generic.List<Material>();
        TextMesh _journeyDisplay;

        static readonly Color HullDark = new Color(0.075f, 0.085f, 0.105f);
        static readonly Color HullMid = new Color(0.145f, 0.165f, 0.205f);
        static readonly Color HullLight = new Color(0.30f, 0.34f, 0.40f);
        static readonly Color NeonCyan = new Color(0.20f, 0.92f, 1.00f);
        static readonly Color NeonBlue = new Color(0.22f, 0.55f, 1.00f);
        static readonly Color NeonSoft = new Color(0.72f, 0.90f, 1.00f);
        static readonly Color SeatColor = new Color(0.12f, 0.135f, 0.175f);

        void Awake()
        {
            Instance = this;
            Build();
        }

        public static TrainRide Ensure(Vector3 stationReturn)
        {
            if (Instance != null) { Instance.StationReturn = stationReturn; return Instance; }
            var go = new GameObject("TrainRide");
            go.transform.position = new Vector3(0f, 0f, 300f);
            var t = go.AddComponent<TrainRide>();
            t.StationReturn = stationReturn;
            return t;
        }

        // ------------------------------------------------------------------ 构建

        void Build()
        {
            if (_built) return;
            _built = true;

            _cabin = new GameObject("Cabin").transform;
            _cabin.SetParent(transform, false);

            // Leartes SM_Train_A 的原点位于转向架附近。旋转后，地面在 2.07 m，车厢中点在 14.30 m。
            var car=Instantiate(Resources.Load<GameObject>("Transit/PassengerCar"),_cabin,false);
            car.transform.localRotation=Quaternion.Euler(0,90,0);
            car.transform.localPosition=new Vector3(0,-2.07f,-14.30f);
            foreach(var c in car.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var lod in car.GetComponentsInChildren<LODGroup>())lod.ForceLOD(0);

            // 碰撞保持静止，避免车身视觉晃动拖动玩家。
            void Barrier(Vector3 center,Vector3 size)
            {
                var box=gameObject.AddComponent<BoxCollider>();
                box.center=center;
                box.size=size;
            }
            Barrier(new Vector3(0,-.1f,0),new Vector3(3.8f,.2f,28.8f));
            Barrier(new Vector3(0,3.21f,0),new Vector3(3.8f,.2f,28.8f));
            foreach(int side in new[]{-1,1})
            {
                Barrier(new Vector3(0,1.5f,side*14.15f),new Vector3(3.8f,3,.24f));
                Barrier(new Vector3(side*1.82f,1.5f,0),new Vector3(.15f,3,28.6f));
                Barrier(new Vector3(side*1.46f,.48f,0),new Vector3(.86f,.96f,28.6f));
            }
            for(int i=-3;i<=3;i++)
            {
                var lamp=new GameObject("车内照明").AddComponent<Light>();
                lamp.transform.SetParent(_cabin,false);
                lamp.transform.localPosition=new Vector3(0,2.53f,i*4);
                lamp.range=5.8f;
                lamp.intensity=1.12f;
                lamp.color=new Color(.94f,.97f,1);
                lamp.renderMode=LightRenderMode.ForcePixel;
            }

            BuildScenery();

            // 车厢前端的下车交互点
            var leaveGo = new GameObject("TrainLeavePoint");
            leaveGo.transform.SetParent(_cabin, false);
            leaveGo.transform.localPosition = leavePoint;
            var lc = leaveGo.AddComponent<BoxCollider>();
            lc.isTrigger = true;
            lc.size = new Vector3(1.8f, 2.4f, 1.0f);
            leaveGo.AddComponent<TrainLeavePoint>();
            var relayPrefab=Resources.Load<GameObject>("Transit/RelayTerminal");
            var relay=Instantiate(relayPrefab,_cabin,false);
            relay.transform.localPosition=new Vector3(1.42f,.02f,3.65f);
            relay.transform.localRotation=Quaternion.Euler(0,-90,0);
            foreach(var c in relay.GetComponentsInChildren<Collider>(true))c.isTrigger=true;
            relay.AddComponent<TrainRelayPoint>();
            var display=new GameObject("JourneyDisplay");display.transform.SetParent(_cabin,false);display.transform.localPosition=new Vector3(0,2.36f,13.94f);
            display.transform.localRotation=Quaternion.identity;
            _journeyDisplay=display.AddComponent<TextMesh>();_journeyDisplay.font=UI.CjkFont.Get();_journeyDisplay.fontSize=40;_journeyDisplay.characterSize=.042f;_journeyDisplay.anchor=TextAnchor.MiddleCenter;
            display.GetComponent<MeshRenderer>().sharedMaterial=_journeyDisplay.font.material;
        }

        void BuildScenery()
        {
            _sceneryRoot = new GameObject("Scenery").transform;
            _sceneryRoot.SetParent(transform, false);

            var concrete=Mat(new Color(.14f,.17f,.21f),.22f);
            var edge=Mat(new Color(1,.52f,.15f),1.4f);
            Slab("RailBed",new Vector3(0,-.65f,0),new Vector3(32,.5f,360),concrete,_sceneryRoot,false);
            foreach(int side in new[]{-1,1})
            {
                Slab("Viaduct",new Vector3(side*5,.05f,0),new Vector3(.35f,1,360),concrete,_sceneryRoot,false);
                Slab("SafetyLine",new Vector3(side*5,.58f,0),new Vector3(.37f,.055f,360),edge,_sceneryRoot,false);
                Slab("Rail",new Vector3(10.5f+side,-.26f,0),new Vector3(.14f,.28f,360),concrete,_sceneryRoot,false);
            }
            var towers=new GameObject[3];
            for(int i=0;i<towers.Length;i++)towers[i]=Resources.Load<GameObject>("Transit/City"+(1+i));
            _city = new Transform[24];
            var cityRnd = new System.Random(90210);
            for (int i=0;i<_city.Length;i++)
            {
                var b=new GameObject("Skyline"+i).transform;
                b.SetParent(_sceneryRoot,false);
                if(!towers[i%3]){Destroy(b.gameObject);continue;}
                var building=Instantiate(towers[i%3],b,false);
                foreach(var c in building.GetComponentsInChildren<Collider>())c.enabled=false;
                var rs=building.GetComponentsInChildren<Renderer>();
                var bounds=rs[0].bounds;
                foreach(var r in rs)bounds.Encapsulate(r.bounds);
                building.transform.localScale*=Mathf.Min(18/bounds.size.x,13/bounds.size.z);
                bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                building.transform.position+=b.position-bounds.center;
                b.localPosition=new Vector3(i%2==0?26:42,(float)cityRnd.NextDouble()*5,-168+i*14);
                _city[i]=b;
            }

            // 隧道光环：整圈发光框，从头顶掠过，速度感主要靠它
            _arches = new Transform[7];
            var archMat = Mat(NeonBlue, 2.6f);
            for (int i = 0; i < _arches.Length; i++)
            {
                var a = new GameObject("Arch" + i).transform;
                a.SetParent(_sceneryRoot, false);
                a.localPosition = new Vector3(0f, 0f, -56f + i * 16f);
                Slab("Top", new Vector3(0f, 7.2f, 0f), new Vector3(15f, 0.22f, 0.35f), archMat, a, false);
                Slab("L", new Vector3(-7.4f, 3.6f, 0f), new Vector3(0.22f, 7.2f, 0.35f), archMat, a, false);
                Slab("R", new Vector3(7.4f, 3.6f, 0f), new Vector3(0.22f, 7.2f, 0.35f), archMat, a, false);
                _arches[i] = a;
            }

            // 近景：发光支撑塔柱，循环后退
            int poleCount = 14;
            _poles = new Transform[poleCount];
            var poleMat = Mat(new Color(0.10f, 0.11f, 0.14f), 0f, 1f, 0.8f, 0.6f);
            var poleGlow = Mat(NeonBlue, 2.2f);
            for (int i = 0; i < poleCount; i++)
            {
                var root = new GameObject("Pylon" + i).transform;
                root.SetParent(_sceneryRoot, false);
                int side = (i % 2 == 0) ? -1 : 1;
                root.localPosition = new Vector3(side * 7.4f, 0f, -length * 0.5f + i * 3.4f);

                Slab("Body", new Vector3(0f, 2.6f, 0f), new Vector3(0.55f, 5.2f, 0.55f), poleMat, root, false);
                Slab("Glow", new Vector3(0f, 2.6f, -0.30f), new Vector3(0.10f, 4.6f, 0.06f), poleGlow, root, false);
                Slab("Cap", new Vector3(0f, 5.3f, 0f), new Vector3(0.9f, 0.12f, 0.9f), poleGlow, root, false);
                _poles[i] = root;
            }

            // 对面轨道上驶过的第二辆列车
            BuildPassingTrain();
            foreach(var arch in _arches)
            {
                Slab("ServiceWall",new Vector3(-7.8f,3.3f,0),new Vector3(.4f,8,16),concrete,arch,false);
                Slab("ServiceLine",new Vector3(-7.55f,1.4f,0),new Vector3(.1f,.15f,16),edge,arch,false);
                Slab("Overpass",new Vector3(0,7.5f,0),new Vector3(16,.35f,16),concrete,arch,false);
            }
        }

        /// <summary>窗外掠过的另一辆列车：对面轨道，速度更快。</summary>
        void BuildPassingTrain()
        {
            var root = new GameObject("PassingTrain").transform;
            root.SetParent(_sceneryRoot, false);

            var passing=Instantiate(Resources.Load<GameObject>("Transit/PassengerCar"),root,false);
            passing.transform.localRotation=Quaternion.Euler(0,-90,0);
            passing.transform.localPosition=new Vector3(0,-2.07f,14.3f);
            foreach(var c in passing.GetComponentsInChildren<Collider>(true))c.enabled=false;
            root.localPosition = new Vector3(10.5f, 0f, 40f);
            _passTrain = root;
            _passZ = 40f;
        }

        Material Mat(Color c, float emission, float alpha = 1f, float smooth = 0.1f, float metallic = 0f)
        {
            var sh = Shader.Find("Standard");
            var m = new Material(sh != null ? sh : Shader.Find("Diffuse"));
            _ownedMaterials.Add(m);
            m.color = new Color(c.r, c.g, c.b, alpha);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (metallic > 0f && m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            if (alpha < 1f)
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = 3000;
            }
            return m;
        }

        static GameObject Slab(string name, Vector3 localPos, Vector3 scale, Material mat, Transform parent, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) { c.enabled = false; Object.Destroy(c); }
            }
            return go;
        }

        // ------------------------------------------------------------------ 上下车

        public void Board()
        {
            if(Riding||!TransitJourney.HasTicket)return;
            var pz = Object.FindObjectOfType<PlayerPetrify>();
            if (pz == null) return;
            nextScene=TransitJourney.Destination;
            _player = pz.transform;
            Riding = true;
            _rideTime = 0f;
            _arriving = false;
            _relayFault=false;
            UI.ObjectiveHud.Ensure().Show("已登车 · 留意广播与目的地显示",0,0);
            TeleportPlayer(transform.TransformPoint(boardPoint));
            _player.GetComponent<ThirdPersonController>()?.SetYaw(transform.eulerAngles.y);
            AudioDirector.Instance?.Play(SfxId.DoorOpen, 0.7f, 0.9f);
            UI.StoryBanner.Show("列车启动", "气密门合拢。目的地：" + SceneLoader.DisplayName(nextScene) + "。窗外的灯光开始后退。", 3.2f);
        }

        public void Leave()
        {
            if(!Riding)return;
            if(_arrivalRoutine!=null){StopCoroutine(_arrivalRoutine);_arrivalRoutine=null;}
            Riding = false;
            _rideTime = 0f;
            _arriving = false;
            _relayFault=false;
            TeleportPlayer(StationReturn);
            int refund=TransitJourney.Cancel();
            CheckpointSystem.Capture("返回站台 · 行程已取消");
            UI.StoryBanner.Show("返回站台",refund>0?"本次车票已取消，退回 "+refund+" 信用点。":"已返回站台，可重新选择目的地。",4);
            if(NeonExperience.Instance)NeonExperience.Instance.ShowObjective();else StationExperience.ShowObjective();
            AudioDirector.Instance?.Play(SfxId.DoorClose, 0.7f, 1f);
        }

        /// <summary>到站：淡出后切到下一关（霓虹街区）。</summary>
        System.Collections.IEnumerator ArriveRoutine()
        {
            UI.StoryBanner.Show("到站", "列车减速。" + SceneLoader.DisplayName(nextScene) + "即将抵达。", 2.6f);
            yield return new WaitForSeconds(2.6f);
            while(Riding&&(InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning)))yield return null;
            if (Riding&&TransitJourney.HasTicket&&TransitJourney.CanDepart(nextScene,out var reason)) SceneLoader.Load(nextScene, SceneLoader.DisplayName(nextScene));
            else if(Riding){_arriving=false;UI.StoryBanner.Show("暂时无法抵达","请在前端车门返回站台，取消车票后重新出发。",5);}
        }
        public void InspectRelay()
        {
            if(!Riding||!_relayFault||InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning))return;
            if(!SaveSystem.Data.trainRelayInspected)
            {
                SaveSystem.Data.trainRelayInspected=true;SaveSystem.Save();
                UI.StoryBanner.ShowUrgent("配电检查完成","发现辅助供电跳闸。再次对准终端按 F，复位线路。",4);
                UI.ObjectiveHud.Ensure().Show("车载配电 · 按 F 复位线路",1,2);return;
            }
            SaveSystem.Data.trainRelayRestored=true;SaveSystem.Save();_relayFault=false;
            CheckpointSystem.Capture("列车供电恢复 · 凭票继续");
            UI.StoryBanner.ShowUrgent("供电恢复","车厢照明重新稳定，列车继续运行。抵达后先确认当地补给点。",4);
            UI.ObjectiveHud.Ensure().Show("线路恢复 · 等待抵达目的地",1,1);
        }

        void TeleportPlayer(Vector3 world)
        {
            if (_player == null) return;
            var cc = _player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _player.position = world;
            var movement=_player.GetComponent<ThirdPersonController>();if(movement!=null)movement.ResetVerticalMotion();
            if (cc != null) cc.enabled = true;
        }

        void Update()
        {
            if (!_built) return;
            if(Core.SceneLoader.IsLoading||(Core.GameFlow.Instance!=null&&!Core.GameFlow.Instance.IsRunning))return;
            _time += Time.deltaTime;
            float travelScale=Riding&&!_relayFault?1:0;
            if(_journeyDisplay!=null)_journeyDisplay.text=!Riding?"列车待发":(_relayFault?"辅助供电异常\n请检查右侧配电终端":"开往 "+SceneLoader.DisplayName(nextScene)+"\n运行中");

            // 窗外楼群后退
            if (_city != null)
            {
                float span = _city.Length * 14f;
                for (int i = 0; i < _city.Length; i++)
                {
                    if (_city[i] == null) continue;
                    var p = _city[i].localPosition;
                    p.z -= 26f * Time.deltaTime*travelScale;
                    if (p.z < -span * 0.5f) p.z += span;
                    _city[i].localPosition = p;
                }
            }
            // 隧道光环掠过
            if (_arches != null)
            {
                float span = _arches.Length * 16f;
                for (int i = 0; i < _arches.Length; i++)
                {
                    if (_arches[i] == null) continue;
                    var p = _arches[i].localPosition;
                    p.z -= 40f * Time.deltaTime*travelScale;
                    if (p.z < -span * 0.5f) p.z += span;
                    _arches[i].localPosition = p;
                }
            }

            // 近景塔柱循环后退
            if (_poles != null)
            {
                float span = _poles.Length * 3.4f;
                for (int i = 0; i < _poles.Length; i++)
                {
                    if (_poles[i] == null) continue;
                    var p = _poles[i].localPosition;
                    p.z -= 30f * Time.deltaTime*travelScale;
                    if (p.z < -length * 0.5f - 8f) p.z += span;
                    _poles[i].localPosition = p;
                }
            }

            // 对面轨道列车掠过
            if (_passTrain != null)
            {
                _passZ -= 46f * Time.deltaTime*travelScale;
                if (_passZ < -70f) _passZ = 70f;
                _passTrain.localPosition = new Vector3(10.5f, 0f, _passZ);
            }

            // 车厢轻微晃动
            if (_cabin != null && Riding&&!_relayFault)
            {
                float s = Mathf.Sin(_time * 9.3f) * shakeAmount + Mathf.Sin(_time * 3.1f) * shakeAmount * 0.5f;
                _cabin.localPosition = new Vector3(0f, s, 0f);
                _cabin.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 5.7f) * 0.25f);
            }

            // 到站判定
            if (Riding && !_arriving)
            {
                if(!_relayFault)_rideTime += Time.deltaTime;
                if(_rideTime>=4&&!SaveSystem.Data.trainRelayRestored&&nextScene!=CampaignRoute.City&&nextScene!=CampaignRoute.Station)
                {
                    if(!_relayFault)
                    {
                        _relayFault=true;AudioDirector.Instance?.Play(SfxId.DoorLocked,.7f,.7f);
                        UI.StoryBanner.ShowUrgent("列车异常停车","广播：辅助供电跳闸。请查看车厢中央靠右的配电终端，靠近并按 F 检查。",7);
                        UI.ObjectiveHud.Ensure().Show("异常停车 · 检查右侧配电终端",0,2);
                    }
                    return;
                }
                if (_rideTime >= rideDuration)
                {
                    _arriving = true;
                    _arrivalRoutine=StartCoroutine(ArriveRoutine());
                }
            }
        }
        void OnDestroy(){if(Instance==this)Instance=null;foreach(var material in _ownedMaterials)if(material!=null)Destroy(material);}
    }

    /// <summary>站台上的车门：按 F 上车。</summary>
    public class TrainBoardPoint : MonoBehaviour, IInteractable
    {
        public Vector3 stationReturn;
        public int fare = 200;

        public string Hint
        {
            get
            {
                if(gameObject.scene.name=="W4_NeonStreet")return "空轨登车 · 中转站免费 / 城际 200 信用点";
                return TrainRide.Instance != null && TrainRide.Instance.Riding ? "列车 · 已在车上" : "列车 · 选择目的地（单程 " + TransitJourney.TicketPrice + " 信用点）";
            }
        }

        public bool CanInteract { get { return TrainRide.Instance == null || !TrainRide.Instance.Riding; } }

        public void Interact()
        {
            if (TrainRide.Instance != null && TrainRide.Instance.Riding) return;
            TrainDestinationPanel.Open(stationReturn, fare);
        }
    }

    /// <summary>车厢前端的车门：按 F 下车回到站台。</summary>
    public class TrainLeavePoint : MonoBehaviour, IInteractable
    {
        public string Hint { get { return "中止行程 · 返回站台并退票（F）"; } }
        public bool CanInteract { get { return TrainRide.Instance!=null&&TrainRide.Instance.Riding&&!SceneLoader.IsLoading&&!InputReader.blocked; } }

        public void Interact()
        {
            if (TrainRide.Instance != null) TrainRide.Instance.Leave();
        }
    }
    public sealed class TrainRelayPoint:MonoBehaviour,IInteractable
    {
        public string Hint=>SaveSystem.Data.trainRelayInspected?"车载配电 · 按 F 复位线路":"车载配电 · 按 F 检查故障";
        public bool CanInteract=>TrainRide.Instance!=null&&TrainRide.Instance.RelayFault&&!InputReader.blocked;
        float _next;
        public void Interact(){if(!CanInteract||Time.time<_next)return;_next=Time.time+.4f;TrainRide.Instance.InspectRelay();}
    }
}
