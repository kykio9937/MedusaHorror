using UnityEngine;
using MedusaHorror.Core;

namespace MedusaHorror.Gameplay
{
    public static class StationQuestCatalog
    {
        public const string Bag="w3_bag", Search="w3_lost_passenger", Signal="w3_signal";
        static QuestDef Job(string id,string who,string title,string desc,int coins)
        {
            return new QuestDef{id=id,npcName=who,title=title,desc=desc,kind=QuestKind.Reach,
                targetTag=id,need=1,rewardCoins=coins,rewardXp=80};
        }

        public static readonly QuestDef[] Jobs={
            Job(Bag,"许婶","蓝线缝过的包","去西站台北端查找遗失的包，交还给西侧长椅上的许婶。",60),
            Job(Search,"安保员陆川","末班车的空座位","向安保员报备，经南端天桥去东站台找小满，再向陆川报平安。",80),
            Job(Signal,"维修员方宁","断电后的回声","在东站台维修员处接单，沿东站台往南，在天桥楼梯前调查工具箱，回报方宁。",100)
        };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register(){foreach(var j in Jobs)QuestSystem.Register(j);}
        public static string Journal()
        {
            string s="\n\n自由委托 · 任意顺序，交谈后再按 F 接取";
            foreach(var j in Jobs)
                s+="\n"+j.npcName+" · "+j.title+" · "+(QuestSystem.Claimed(j.id)?"已交付":QuestSystem.Ready(j.id)?"待交付":QuestSystem.Accepted(j.id)?"进行中":"可接取")+" · "+j.rewardCoins+" 信用点\n"+j.desc;
            return s;
        }
    }
}
