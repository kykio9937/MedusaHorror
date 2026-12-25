using System.Linq;
using UnityEngine;
using MedusaHorror.Core;
namespace MedusaHorror.Gameplay
{
    public sealed class DroppedBackpackPickup:MonoBehaviour,IInteractable
    {
        public string bagId;
        public string Hint=>"遗失背包 · F 取回物品";
        public bool CanInteract=>!MedusaHorror.Player.InputReader.blocked;
        public void Interact()
        {
            if(!CanInteract)return;var bag=SaveSystem.Data.droppedBackpacks.FirstOrDefault(b=>b.id==bagId);if(bag==null)return;
            var data=SaveSystem.Data;
            var original=data.items;
            var next=original.Select(i=>new ItemStack{id=i.id,name=i.name,count=i.count,desc=i.desc,kind=i.kind}).ToList();
            foreach(var item in bag.items)
            {
                var stack=next.FirstOrDefault(i=>i.id==item.id);
                if(stack==null)next.Add(item);
                else stack.count+=item.count;
            }
            int index=data.droppedBackpacks.IndexOf(bag);
            data.items=next;
            data.droppedBackpacks.RemoveAt(index);
            if(!SaveSystem.TrySave())
            {
                data.items=original;
                data.droppedBackpacks.Insert(index,bag);
                return;
            }
            Inventory.Notify();
            LootToast.Show("已取回遗失背包");Destroy(gameObject);
        }
    }
}
