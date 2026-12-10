using UnityEngine;
using MedusaHorror.UI;
namespace MedusaHorror.Gameplay
{
    public sealed class SurvivalMerchant:MonoBehaviour,IInteractable
    {
        public string Hint=>"补给商人 · 食物 / 饮水 / 急救";
        public bool CanInteract=>!InteractionPanelInput.GameplayBlocked;
        public void Interact(){SurvivalShop.Open();}
    }
}
