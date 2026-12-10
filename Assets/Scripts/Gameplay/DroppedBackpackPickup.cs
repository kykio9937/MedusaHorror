using System.Linq;
using UnityEngine;
using MedusaHorror.Core;
namespace MedusaHorror.Gameplay
{
    public sealed class DroppedBackpackPickup:MonoBehaviour,IInteractable
    {
        public string bagId;
        public string Hint=>"遗失背包 · E 取回物品";
        public bool CanInteract=>!MedusaHorror.Player.InputReader.blocked;
        public void Interact()
        {
            if(!CanInteract)return;var bag=SaveSystem.Data.droppedBackpacks.FirstOrDefault(b=>b.id==bagId);if(bag==null)return;
            var items=bag.items.ToArray();SaveSystem.Data.droppedBackpacks.Remove(bag);
            foreach(var i in items)Inventory.Add(i.id,i.name,i.count,i.desc,i.kind);SaveSystem.Save();LootToast.Show("已取回遗失背包");Destroy(gameObject);
        }
    }
}
