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
        public string Hint => !LevelAllowed ? label + " · " + minimumLevel + " 级开放（当前 " + Progression.Level + "）" : label;
        public bool CanInteract => !SceneLoader.IsLoading;
        bool LevelAllowed=>Progression.Level>=minimumLevel||(destination==CampaignRoute.Station&&FortressSiege.TransitUnlocked);
        public bool Available => LevelAllowed && CampaignRoute.CanTravel(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, destination, out _);
        public void Interact()
        {
            if(!CanInteract)return;
            if (!LevelAllowed) { LootToast.Show(Hint); return; }
            if(trainingHub){MedusaHorror.UI.W2ChoicePanel.OpenTraining();return;}
            SceneLoader.Load(destination);
        }
    }
}
