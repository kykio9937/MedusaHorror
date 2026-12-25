using System.Collections;
using UnityEngine;
using MedusaHorror.Core;

namespace MedusaHorror.Gameplay
{
    public class StrongholdArrival : MonoBehaviour
    {
        IEnumerator Start()
        {
            while (SceneLoader.IsLoading) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            var player=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            if(player!=null && CampaignRoute.PreviousScene==CampaignRoute.Wild)
            {
                var entrance=System.Array.Find(FindObjectsOfType<WorldTravelPoint>(),p=>p.destination==CampaignRoute.Wild);
                var layout=FindObjectOfType<FortressLayout>();
                var arrival=layout!=null?layout.safeSpawn:player.transform.position;
                if(entrance!=null&&UnityEngine.AI.NavMesh.SamplePosition(entrance.transform.position+entrance.transform.forward*2,out var hit,4,UnityEngine.AI.NavMesh.AllAreas))arrival=hit.position+Vector3.up*.15f;
                var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=arrival;cc.enabled=true;
            }
            GuardCaptain.ShowObjective();
            // 队长所有剧情由玩家靠近后按 F 发起，抵达主城不再自动打开对话。
        }
    }
}
