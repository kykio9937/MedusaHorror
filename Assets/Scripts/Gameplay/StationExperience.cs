using System.Collections;
using MedusaHorror.Core;
using MedusaHorror.Player;
using MedusaHorror.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MedusaHorror.Gameplay
{
    public sealed class StationExperience:MonoBehaviour
    {
        float _reminder;
        void Update()
        {
            _reminder-=Time.deltaTime;
            if(_reminder<=0&&!InputReader.blocked&&(TrainRide.Instance==null||!TrainRide.Instance.Riding))
            {_reminder=8;ShowObjective();}
        }
        public static void Ensure(){if(FindObjectOfType<StationExperience>()==null)new GameObject("StationExperience").AddComponent<StationExperience>();}
        IEnumerator Start()
        {
            while(SceneLoader.IsLoading)yield return null;
            yield return new WaitForSeconds(.8f);
            var player=FindObjectOfType<ThirdPersonController>();var board=FindObjectOfType<TrainBoardPoint>();
            if(player==null||board==null)yield break;
            // 使用固定出生区坐标，不随检查点恢复后的位置重复漂移。
            var dispatchAnchor=GameObject.Find("StationDispatchAnchor");
            Vector3 spot=dispatchAnchor!=null?dispatchAnchor.transform.position:new Vector3(1.2f,.5f,4.1f);
            float closest=6;
            foreach(var ground in Physics.RaycastAll(spot+Vector3.up*2,Vector3.down,5,~0,QueryTriggerInteraction.Ignore))
                if(!ground.transform.IsChildOf(player.transform)&&ground.normal.y>.6f&&ground.distance<closest){closest=ground.distance;spot=ground.point;}
            var prefab=Resources.Load<GameObject>("Transit/DispatchTerminal");
            var root=prefab!=null?Instantiate(prefab):GameObject.CreatePrimitive(PrimitiveType.Cube);root.name="StationDispatchConsole";
            root.transform.SetParent(transform,false);root.transform.position=spot;
            root.transform.rotation=Quaternion.Euler(0,180,0);
            root.AddComponent<StationBriefingPoint>();
            if(board.GetComponent<ProximityNotice>()==null)board.gameObject.AddComponent<ProximityNotice>();
            board.GetComponent<ProximityNotice>().title="列车入口";
            var notice=board.GetComponent<ProximityNotice>();notice.description="按 E 选择目的地；所有线路（含返回堡垒）单程200信用点。未完成车票可以继续使用。";notice.radius=6;
            ShowObjective();
            StoryBanner.Show("站台广播",TransitJourney.HasTicket?"检测到未完成车票。前往列车入口，选择继续行程，无需重新付款。":"先查看身旁的调度终端，了解线路与车票；也可直接前往地图绿色列车标记。",6);
        }
        public static void ShowObjective()
        {
            ObjectiveHud.Ensure().Show(TransitJourney.HasTicket?"凭票继续 · 前往列车入口":"远行准备 · 查看线路 / 前往列车入口",0,1);
        }
    }
    public sealed class StationBriefingPoint:MonoBehaviour,IInteractable
    {
        public string Hint=>"调度终端 · 线路说明 / 保存进度";
        public bool CanInteract=>!DialogueSystem.IsOpen&&!InputReader.blocked;
        public void Interact()
        {
            if(!CanInteract)return;
            DialogueSystem.Ensure().Play("中转站调度广播",new[]{
                "这里是荒原与城际线路的中转站。沿地图上的绿色列车标记前往登车口，按 E 选择目的地。",
                "值班员留了一段录音。三声短响，一声长响。昨晚最后一班霓虹列车进站后，录音里就多了这个声音。","霓虹街区设有补给与义体商店，适合作为远行的第一站；异星之门是更深处的探索区域。所有线路单程200信用点，返回堡垒同样收费，请预留返程费用。",
                "车票只扣款一次。若中途读取存档，会回到站台，保留车票和配电处理进度。前往登车口选择继续；在车上撤回站台会退回本次票款。",
                "旧隧道偶有供电故障。若列车异常停车，请查看车厢中央靠右的配电终端，先检查再复位。废弃站台探索是可选活动，不影响正常乘车。"
            },()=>{SaveSystem.Data.stationBriefingRead=true;SaveSystem.Save();CheckpointSystem.Capture("中转站调度终端");StationExperience.ShowObjective();LootToast.Show("线路说明已记录 · 检查点已保存");});
        }
    }
    public sealed class NeonTrainArrival:MonoBehaviour
    {
        IEnumerator Start()
        {
            while(SceneLoader.IsLoading)yield return null;yield return new WaitForSeconds(1);
            StoryBanner.Show("霓虹站 · 抵达", "自由探索与生存。可以先整备，也可直接探索或撤离；联络台提供可选支线。返回堡垒的列车也需200信用点，请预留返程费。",7);
        }
    }
}
