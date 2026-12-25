using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.UI;
namespace MedusaHorror.Gameplay
{
    public sealed class FortressRecoveryPoint:MonoBehaviour,IInteractable
    {
        public int piece=-1;
        public string label="重建传送门";
        GameObject rebuiltPortal;
        void Update()
        {
            if(piece>=0||SaveSystem.Data.fortressOutcome!=4||rebuiltPortal!=null)return;
            rebuiltPortal=new GameObject("村庄重建传送门");rebuiltPortal.transform.SetParent(transform,false);rebuiltPortal.transform.localPosition=new Vector3(2,0,0);rebuiltPortal.AddComponent<PortalFrame>();
        }
        public string Hint=>label;
        public bool CanInteract=>!SceneLoader.IsLoading&&!DialogueSystem.IsOpen;
        public void Interact()
        {
            var d=SaveSystem.Data;
            if(d.fortressOutcome<3){DialogueSystem.Ensure().Play("村庄工匠",new[]{"这些备用组件用于紧急撤离。先守住堡垒，如果护罩失守，我们会在这里重新组装传送门。"});return;}
            if(piece>=0)
            {
                int bit=1<<piece;if((d.rebuildSalvageMask&bit)!=0){LootToast.Show("这处组件已经回收");return;}
                d.rebuildSalvageMask|=bit;Inventory.AddPending("rebuild_"+piece,piece==0?"相位线圈":piece==1?"能源电池":"控制芯片",1,"用于重建撤离传送门","任务");SaveSystem.Save();Inventory.Notify();LootToast.Show("回收到传送组件（"+Count(d.rebuildSalvageMask)+"/3）");return;
            }
            if(d.fortressOutcome==4){SceneLoader.Load(CampaignRoute.Station);return;}
            if(d.rebuildSalvageMask!=7){LootToast.Show("需要3种组件：村庄药箱、北端终端、南端餐馆附近。进度 "+Count(d.rebuildSalvageMask)+"/3");return;}
            for(int i=0;i<3;i++)if(Inventory.Count("rebuild_"+i)<1){LootToast.Show("有组件不在背包中，请取回组件后再组装。");return;}
            for(int i=0;i<3;i++)Inventory.RemovePending("rebuild_"+i,1);d.fortressOutcome=4;SaveSystem.Save();Inventory.Notify();LootToast.Show("传送门重建完成，按 F 前往 W3。流浪者身份仍保留，前往新世界寻找归处。");
        }
        static int Count(int n){int count=0;while(n>0){count+=n&1;n>>=1;}return count;}
    }
}
