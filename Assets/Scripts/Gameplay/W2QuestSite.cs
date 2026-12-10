using UnityEngine;
using MedusaHorror.Core;
namespace MedusaHorror.Gameplay
{
    public sealed class W2QuestSite:MonoBehaviour,IInteractable
    {
        public string questId;
        public string actionLabel;
        public string Hint=>actionLabel;
        public bool CanInteract=>!DialogueSystem.IsOpen&&!SceneLoader.IsLoading;
        public void Interact()
        {
            var q=W2SideQuests.Get(questId);if(q==null)return;
            if(!QuestSystem.Accepted(questId)){LootToast.Show("先与"+q.npcName+"交谈，了解这项委托。");return;}
            if(QuestSystem.Progress(questId)>=1){LootToast.Show("记录已完成，返回向"+q.npcName+"报告。");return;}
            DialogueSystem.Ensure().Play("调查记录",new[]{actionLabel+"完成。",q.title+"：记录已写入任务面板，返回向"+q.npcName+"报告。"},()=>QuestSystem.Report(QuestKind.Reach,q.targetTag));
        }
    }
}
