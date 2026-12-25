using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.Player;
using static MedusaHorror.Gameplay.StationQuestCatalog;

namespace MedusaHorror.Gameplay
{
    public sealed class StationNpcDialogue:MonoBehaviour,IInteractable
    {
        public enum Role { Resident, Guard, Mechanic, Luggage, Missing, Log, Visitor, Patrol, Commuter }
        public Role role;
        public string speaker;
        public Vector3 patrolEnd;
        Vector3 start,goal;
        float pause;
        Animator actor;
        public bool CanInteract=>!DialogueSystem.IsOpen&&!InputReader.blocked&&!SceneLoader.IsLoading
            &&(role!=Role.Luggage||!QuestSystem.Ready(Bag)&&!QuestSystem.Claimed(Bag));
        string pending;
        float until;
        Transform listener;
        bool Confirming=>pending!=null && listener && Time.unscaledTime<until &&
            (listener.position-transform.position).sqrMagnitude<12.25f && !QuestSystem.Accepted(pending);
        public string Hint=>Confirming?"接取可选委托 · "+QuestSystem.Get(pending).title:
            speaker+" · "+(role==Role.Log||role==Role.Luggage?"调查":"交谈");
        public bool Tracked=>role switch {
            Role.Resident=>QuestSystem.Ready(Bag),
            Role.Guard=>QuestSystem.Ready(Search),
            Role.Mechanic=>QuestSystem.Ready(Signal),
            Role.Luggage=>QuestSystem.Accepted(Bag)&&CanInteract,
            Role.Missing=>QuestSystem.Accepted(Search)&&!QuestSystem.Ready(Search)&&!QuestSystem.Claimed(Search),
            Role.Log=>QuestSystem.Accepted(Signal)&&!QuestSystem.Ready(Signal)&&!QuestSystem.Claimed(Signal),_=>false};
        void Start()
        {
            if(role==Role.Luggage&&!CanShowBag)gameObject.SetActive(false);
            start=transform.position;goal=patrolEnd;actor=GetComponentInChildren<Animator>();
        }
        bool CanShowBag=>!QuestSystem.Ready(Bag)&&!QuestSystem.Claimed(Bag);
        void Update()
        {
            if(pending!=null&&!Confirming)pending=null;
            if(patrolEnd==Vector3.zero||!actor)return;
            pause-=Time.deltaTime;
            bool walking=pause<=0&&!DialogueSystem.IsOpen&&!InputReader.blocked;
            actor.SetBool("Moving",walking);
            if(!walking)return;
            var dir=goal-transform.position;
            if(dir.sqrMagnitude<.01f){goal=goal==start?patrolEnd:start;pause=2.6f;return;}
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*230);
            if(Vector3.Dot(transform.forward,dir.normalized)>.9f)transform.position=Vector3.MoveTowards(transform.position,goal,Time.deltaTime*1.32f);
        }
        void Talk(string line,System.Action done=null)=>DialogueSystem.Ensure().Play(speaker,line.Split('|'),done);
        void Offer(string id,string offer,string ready,string after)
        {
            var q=QuestSystem.Get(id);
            if(QuestSystem.Claimed(id)){Talk(after);return;}
            if(!QuestSystem.Accepted(id)){
                if(Confirming&&pending==id){
                    pending=null;
                    QuestSystem.Accept(id);
                    if(QuestSystem.Accepted(id))LootToast.Show("已接取 · "+q.title);
                    return;
                }
                Talk(offer+"|"+q.desc+"\n可选委托 · 交谈后再按 F 接取，离开即可略过。",()=>{
                    var player=FindObjectOfType<ThirdPersonController>();
                    listener=player?player.transform:null;
                    until=Time.unscaledTime+12f;
                    pending=id;
                    LootToast.Show("再按 F 接取 · "+q.title+"　离开可略过");
                });
                return;
            }
            if(QuestSystem.Ready(id)){Talk(ready,()=>{if(QuestSystem.Claim(id))LootToast.Show(q.title+" · +"+q.rewardCoins+" 信用点");});return;}
            Talk(q.desc);
        }
        void Record(string id,string line,string idle)
        {
            if(!QuestSystem.Accepted(id)||QuestSystem.Claimed(id)||QuestSystem.Ready(id)){Talk(idle);return;}
            Talk(line,()=>{QuestSystem.Report(QuestKind.Reach,id);LootToast.Show("可向"+QuestSystem.Get(id).npcName+"交付 · "+QuestSystem.Get(id).title);if(role==Role.Luggage)gameObject.SetActive(false);});
        }
        public void Interact()
        {
            if(!CanInteract)return;
            switch(role){
                case Role.Resident:
                    string first=SaveSystem.Data.fortressOutcome switch {
                        2=>"护罩撑住了。我跟小满来接第一批药，过检后就没见着她。",
                        4=>"堡垒塌了。我们挤过旧村刚修好的门，小满把最后一张票塞给了我。",
                        _=>"小满陪我来换药，过了闸机就不见了。"};
                    if(QuestSystem.Claimed(Search)||QuestSystem.Ready(Search))first="听说小满在东站台，我总算能松口气了。可她的包还没找到。";
                    Offer(Bag,first+"|她的包开过线，是我拿蓝线缝的。能帮我找找吗？","是她的包！票根还在。上面盖着东站台的章。|有了票根，她就能去窗口补票了。","小满以前怕黑，一停电就敲三短一长。她说这样我就知道她在哪儿。");break;
                case Role.Guard:
                    Offer(Search,"系统里有位叫小满的乘客，刷票进站后一直没有上车记录。我得留在这里守入口。","人平安就好。我这就接通长椅旁的通话器，让她们报个平安。|小满说断电后广播还在响？东站台的方宁正在追查这件事。","东站台的接车灯亮了。去南端上楼，过桥下楼后沿站台走到头。");break;
                case Role.Mechanic:
                    Offer(Signal,"跳闸那一秒，小满听见了自己的求救声。可那时她还没按下呼叫键。|我得守着旁路电源，往南走，楼梯前的工具箱里有检修记录，帮我抄一下时间。","记录早了整整七分钟。我对过上周的值班录音。有人用备用线路重播了她的求救。|我会把波形发给林岚。到霓虹街区找联络台，比对那边的原始记录。","再遇到停车，检查车厢右侧的配电箱，确认故障后再按一次 F 复位。");break;
                case Role.Luggage:Record(Bag,"背带上有一排蓝色针脚。票夹里夹着一张写着小满名字的票根。","包上绣着一朵蓝花。先问问长椅上的乘客。");break;
                case Role.Missing:Record(Search,"我没上车。停电时我帮方宁扶着应急灯，广播突然放出了我的声音。|请告诉陆川，我就在这儿，别让许婶再等了。","我在等许婶。她认得我的敲门声，三短一长。");break;
                case Role.Log:Record(Signal,"末班车记录  21:06  备用线路收到三短一长。|21:13  主电源跳闸，呼叫按钮首次按下。两段声音的底噪完全相同。","东区备用回路在线。检修记录由方宁保管。");break;
                case Role.Visitor:Talk("第一次去霓虹？下车先看看联络台，再去找水和药。|那里的店招一夜都亮着。只有西边断过一次电，求救声却没停。");break;
                case Role.Patrol:Talk("黄线外是轨道。要去对面，走南边天桥。|返程机在西站台，回堡垒也要留两百信用点。");break;
                default:Talk("上一班车停了七分钟。有人在黑暗里敲窗，整节车厢都静了。");break;
            }
        }
    }
}
