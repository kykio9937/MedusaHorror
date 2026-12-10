using UnityEngine;
using MedusaHorror.Core;

namespace MedusaHorror.Gameplay
{
    [RequireComponent(typeof(BoxCollider))]
    public class WorldTravelPoint : MonoBehaviour, IInteractable
    {
        public string destination;
        public string label;
        public int minimumLevel;
        public bool trainingHub;
        public string Hint => Progression.Level < minimumLevel ? label + " · " + minimumLevel + " 级开放（当前 " + Progression.Level + "）" : label;
        public bool CanInteract => !SceneLoader.IsLoading;
        public bool Available => Progression.Level >= minimumLevel && CampaignRoute.CanTravel(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, destination, out _);
        public void Interact()
        {
            if(!CanInteract)return;
            if (Progression.Level < minimumLevel) { LootToast.Show(Hint); return; }
            if(trainingHub){MedusaHorror.UI.W2ChoicePanel.OpenTraining();return;}
            SceneLoader.Load(destination);
        }
    }
}
