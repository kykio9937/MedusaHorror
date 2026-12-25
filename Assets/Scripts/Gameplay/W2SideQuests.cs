using UnityEngine;
namespace MedusaHorror.Gameplay
{
    public static class W2SideQuests
    {
        public static readonly QuestDef[] All={
            Make("w2_supply","军需员 · 罗恩","堡垒整备","到训练接入站旁核对补给箱，按 F 清点，再向中央广场的军需员报告。","w2_supply_check",90,100),
            Make("w2_medic","医护员 · 林青","送往旧村的药品","旧村庄的篝火旁有一箱药品，找到药箱按 F 核对，回来向堡垒医护员报告。","w2_medicine",120,130),
            Make("w2_watch","巡防员 · 阿岩","城门值守","到堡垒南门外巡防标记处，按 F 检查路况，再向门旁巡防员报告。","w2_gate_check",80,100),
            Make("w2_village_radio","旧村联络员 · 周叔","最后一盏信号灯","检查旧村北端的联络终端，按 F 恢复信号，再回篝火附近找周叔。","w2_radio",110,140),
            Make("w2_village_record","旧村记录员 · 小禾","有人记得这里","到村庄南端餐馆旁，按 F 查看居民名册，再回广场向小禾报告。","w2_record",100,120)
        };
        static QuestDef Make(string id,string npc,string title,string desc,string target,int coins,int xp)=>new QuestDef{id=id,npcName=npc,title=title,desc=desc,kind=QuestKind.Reach,targetTag=target,need=1,rewardCoins=coins,rewardXp=xp};
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){foreach(var q in All)QuestSystem.Register(q);}
        public static QuestDef Get(string id)=>System.Array.Find(All,q=>q.id==id);
    }
}
