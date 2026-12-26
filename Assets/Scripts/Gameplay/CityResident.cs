using MedusaHorror.Core;
using MedusaHorror.UI;
using UnityEngine;
namespace MedusaHorror.Gameplay
{
    public sealed class CityResident : MonoBehaviour,IInteractable
    {
        public string speaker, before, after;
        public string Hint=>speaker+" · 交谈";
        public bool CanInteract=>!InteractionPanelInput.GameplayBlocked;
        public void Interact()
        {
            if(!CanInteract)return;
            DialogueSystem.Ensure().Play(speaker,new[]{SaveSystem.Data.neonContractClaimed?after:before},()=>{});
        }
    }
}
