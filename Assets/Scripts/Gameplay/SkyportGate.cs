using UnityEngine;
namespace MedusaHorror.Gameplay
{
    public sealed class SkyportGate : MonoBehaviour
    {
        public Transform platformReturn;
        void Awake()
        {
            var board=gameObject.AddComponent<TrainBoardPoint>();
            board.stationReturn=platformReturn.position;
        }
    }
}
