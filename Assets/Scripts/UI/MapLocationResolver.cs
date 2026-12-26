using System.Collections.Generic;
using UnityEngine;
using MedusaHorror.Gameplay;

namespace MedusaHorror.UI
{
    /// <summary>区域必须包含玩家才生效；离开后恢复公共区域，避免用最近物件冒充所在房间。</summary>
    public sealed class MapLocationResolver
    {
        struct Area { public Bounds bounds; public string name; public int priority; }
        readonly List<Area> _areas = new List<Area>();
        readonly string _scene;
        public string SceneName { get; private set; }
        public MapLocationResolver(string scene)
        {
            _scene = scene;
            switch (scene)
            {
                case "W2_Stronghold": SceneName="荒原堡垒";
                    Add("北门岗 · 旧村方向",new Vector3(1145,108,1153),new Vector3(39,11,26),4);
                    Add("西区 · 集市",new Vector3(1018,108,1091),new Vector3(22,12,18),4);
                    Add("西区 · 居民区",new Vector3(1018,108,1109),new Vector3(22,12,18),4);
                    Add("西区 · 休息站",new Vector3(1018,108,1075),new Vector3(22,12,14),4);
                    Add("东区 · 军械库",new Vector3(1149,108,1108),new Vector3(23,12,17),4);
                    Add("东区 · 射击场",new Vector3(1149,108,1090),new Vector3(23,12,17),4);
                    Add("东区 · 营房",new Vector3(1149,108,1073),new Vector3(23,12,16),4);
                    Add("南区 · 菜园",new Vector3(1080,108,1033),new Vector3(20,12,18),4);
                    Add("南区 · 净水站",new Vector3(1101,108,1033),new Vector3(22,12,18),4);
                    Add("旧村庄",new Vector3(1457,106,1227),new Vector3(44,18,47),3);
                    Add("旧村庄",new Vector3(1456,106,1149),new Vector3(113,26,304),2);
                    foreach(var captain in Object.FindObjectsOfType<GuardCaptain>())Add("保安队驻地",captain.transform.position+Vector3.up*2,new Vector3(10,8,10),5);
                    foreach(var entrance in Object.FindObjectsOfType<WorldTravelPoint>())
                        Add(entrance.trainingHub?"试炼与训练接入区":entrance.destination=="W0_Base"?"保安队训练场入口":entrance.destination=="W1_Hospital"?"试炼接入区":entrance.destination=="W2_Wasteland"?"荒原出入口":"交通门广场",entrance.transform.position+Vector3.up*2,new Vector3(7,8,7),10);
                    break;
                case "W0_Base": SceneName = "保安队训练场"; break;
                case "W1_Hospital": SceneName = "医疗隔离设施"; break;
                case "W2_Wasteland":
                    SceneName = "旧村庄";
                    var campfire=GameObject.Find("SquareCampfire");
                    var center=campfire!=null?campfire.transform.position:new Vector3(1457.8f,104.1f,1233.2f);
                    Add("村庄中央广场", center+Vector3.up*2, new Vector3(32, 8, 32)); break;
                case "W3_Subway":
                    SceneName = "城际中转站";
                    Add("南端换乘天桥",new Vector3(5,5,-34),new Vector3(30,10,18));
                    Add("东站台 · 登车区",new Vector3(13,1,-10),new Vector3(10,7,30));
                    Add("西站台 · 站务区",new Vector3(-4,1,-10),new Vector3(9,7,30));
                    Add("西侧平行通廊", new Vector3(-9.45f, 2, 0), new Vector3(9.2f, 6, 36));
                    Add("南侧站台", new Vector3(0, 2, -23), new Vector3(8.5f, 6, 22));
                    Add("北侧站台", new Vector3(0, 2, 23), new Vector3(8.5f, 6, 22)); break;
                case "W4_NeonStreet":
                    SceneName = "霓虹街区";
                    Add("南港航站楼 · 升降舱",new Vector3(0,10,-158),new Vector3(8,23,7),12);
                    Add("南港航站楼 · 到达厅",new Vector3(-5,5,-145),new Vector3(44,10,36),8);
                    Add("南港航站楼 · 空轨站台",new Vector3(4,21,-154),new Vector3(64,10,26),8);
                    Add("南港大道",new Vector3(0,2,-103),new Vector3(10,6,48),4);
                    Add("霓虹公寓 7B", new Vector3(-32, 2, -58), new Vector3(5.5f, 4, 7), 20);
                    Add("西市 · 配送街",new Vector3(-78,2,-31),new Vector3(54,9,20),4);
                    Add("北环 · 医护站",new Vector3(-40,2,48),new Vector3(42,9,26),4);
                    Add("东码头 · 仓储区",new Vector3(54,2,16),new Vector3(38,9,40),4);
                    Add("南侧整备街",new Vector3(-20,2,-59),new Vector3(35,5,18),3);
                    Add("旧街探索区",new Vector3(-14,2,-33),new Vector3(38,5,28),2);
                    Add("北侧信号接入区",new Vector3(-14,2,-7),new Vector3(38,5,22),2);break;
                case "W5_AlienGate": SceneName = "异星之门"; break;
                default: SceneName = "未知区域"; break;
            }
            // 动态场景目标在加载完成后缓存，不在每帧遍历全场景。
            foreach (var shop in Object.FindObjectsOfType<ShopPoint>())
                Add(shop.shopName + "附近", shop.transform.position + Vector3.up, new Vector3(9, 5, 9), 5);
            foreach (var board in Object.FindObjectsOfType<TrainBoardPoint>())
                Add(scene=="W4_NeonStreet"?"空轨站台 · 登车口":"列车入口", board.transform.position + Vector3.up, new Vector3(8, 5, 8), 10);
            foreach (var portal in Object.FindObjectsOfType<ExitPortal>())
                Add(scene == "W5_AlienGate" ? "星门控制台" : "星门接入区", portal.transform.position + Vector3.up, new Vector3(8, 5, 8), 4);
        }
        void Add(string name, Vector3 center, Vector3 size, int priority = 1)
        {
            _areas.Add(new Area { name = name, bounds = new Bounds(center, size), priority = priority });
        }
        void Hospital()
        {
            Add("西侧档案病区",new Vector3(-33,2,26),new Vector3(16,6,24),15);
            Add("西侧联络走廊",new Vector3(-21,2,26),new Vector3(10,6,6),15);
            Add("东侧后勤维护区",new Vector3(33,2,62),new Vector3(16,6,24),15);
            Add("东侧维护走廊",new Vector3(21,2,62),new Vector3(10,6,6),15);
            Add("接诊大厅", new Vector3(0, 2, 6), new Vector3(12, 6, 12));
            string[] west = { "值班室", "101 病房", "药房", "102 病房", "103 病房" };
            string[] east = { "104 病房", "检查室", "105 病房", "106 病房", "物资库" };
            for (int i = 0; i < 5; i++)
            {
                Add(west[i], new Vector3(-10, 2, 26 + i * 12), new Vector3(11.6f, 6, 7.8f), 10);
                Add(east[i], new Vector3(10, 2, 26 + i * 12), new Vector3(11.6f, 6, 7.8f), 10);
            }
            Add("手术室", new Vector3(0, 2, 102), new Vector3(15.6f, 6, 11.6f), 10);
            Add("北侧过厅", new Vector3(0, 2, 116), new Vector3(16, 6, 16));
            Add("二楼楼梯", new Vector3(0, 4, 140), new Vector3(4, 10, 16), 20);
            Add("二楼封锁病区", new Vector3(0, 10, 110), new Vector3(19.5f, 5, 28), 10);
            Add("二楼西侧病区", new Vector3(-13, 10, 114), new Vector3(5.5f, 5, 51), 5);
            Add("二楼东侧病区", new Vector3(13, 10, 114), new Vector3(5.5f, 5, 51), 5);
            Add("二楼环形侧廊", new Vector3(0, 10, 140), new Vector3(32, 5, 24));
            Add("天台楼梯", new Vector3(11, 11, 140), new Vector3(4.2f, 7, 18), 20);
        }
        public string AreaName(Vector3 position)
        {
            if((_scene=="W3_Subway"||_scene=="W4_NeonStreet")&&TrainRide.Instance!=null&&TrainRide.Instance.Riding)return TrainRide.Instance.RelayFault?"列车车厢 · 配电故障":"列车车厢 · 行驶中";
            if (_scene == "W1_Hospital") return position.x < 16 ? "医疗隔离区" : position.x < 46 ? "地下供电站" : "核心实验室";
            int priority = int.MinValue; string result = null;
            foreach (var area in _areas)
                if (area.priority > priority && area.bounds.Contains(position)) { result = area.name; priority = area.priority; }
            if (result != null) return result;
            if (_scene=="W2_Stronghold"){
                var p=new Vector3(position.x,0,position.z);
                var road=VillageTrail.Line;
                for(int i=3;i<road.Length-1;i++){
                    var delta=road[i+1]-road[i];
                    if((p-road[i]-delta*Mathf.Clamp01(Vector3.Dot(p-road[i],delta)/delta.sqrMagnitude)).sqrMagnitude<64)return "通往旧村的道路";
                }
                if(p.x>1181||p.x<991||p.z>1166||p.z<1013)return "荒原野外";
            }
            switch (_scene)
            {
                case "W1_Hospital": return position.y > 6.5f ? "二楼公共通道" : "一楼住院走廊";
                case "W2_Wasteland": return "荒原村道";
                case "W3_Subway": return "站台通道";
                case "W4_NeonStreet": return "霓虹街道";
                case "W5_AlienGate": return "异星荒野";
                default: return _scene=="W0_Base"?"综合训练区":"堡垒广场";
            }
        }
        public string FloorName(Vector3 position)
        {
            if (_scene == "W1_Hospital") return position.x < 80 ? "A 区" : position.x < 240 ? "B 区" : "C 区";
            if(_scene=="W4_NeonStreet")
            {
                if(SkyportLift.Active)return SkyportLift.Active.upper?"下行中":"上行中";
                if(OnPlatform(position))return "02 空轨层";
                if(position.z<=-127 && position.z>=-163 && position.x>=-27 && position.x<=17)return "01 到达层";
            }
            return _scene == "W3_Subway" ? "地下站台" : "地面";
        }
        public static bool OnPlatform(Vector3 p) =>
            p.y>=16 && p.x>=-28 && p.x<=36 && p.z>=-166 && p.z<=-140;
        public static string Heading(float yaw)
        {
            string[] directions = { "北", "东北", "东", "东南", "南", "西南", "西", "西北" };
            return directions[Mathf.FloorToInt((Mathf.Repeat(yaw, 360) + 22.5f) / 45) % 8];
        }
    }
}
