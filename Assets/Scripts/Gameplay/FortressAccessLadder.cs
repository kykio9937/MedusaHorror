using System.Collections;
using UnityEngine;
using MedusaHorror.Player;
namespace MedusaHorror.Gameplay
{
    public sealed class FortressAccessLadder:MonoBehaviour,IInteractable
    {
        public Vector3 bottom,top;
        bool busy;
        public string Hint=>"检修梯 · "+(FindObjectOfType<ThirdPersonController>()!=null&&FindObjectOfType<ThirdPersonController>().transform.position.y>(bottom.y+top.y)*.5f?"下楼":"上楼");
        public bool CanInteract=>!busy&&!InputReader.blocked;
        public void Interact(){if(CanInteract)StartCoroutine(Climb());}
        IEnumerator Climb()
        {
            var player=FindObjectOfType<ThirdPersonController>();if(player==null)yield break;
            busy=true;bool wasBlocked=InputReader.blocked;InputReader.blocked=true;var cc=player.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;
            var from=player.transform.position;var to=Mathf.Abs(from.y-bottom.y)<Mathf.Abs(from.y-top.y)?top:bottom;float duration=Mathf.Clamp(Vector3.Distance(from,to)/4,1,7);
            for(float t=0;t<duration;t+=Time.deltaTime){if(player==null)yield break;player.transform.position=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,t/duration));yield return null;}
            player.transform.position=to;if(enabled)cc.enabled=true;InputReader.blocked=wasBlocked;busy=false;
        }
        void OnDisable(){if(busy){InputReader.blocked=false;var player=FindObjectOfType<ThirdPersonController>();if(player!=null)player.GetComponent<CharacterController>().enabled=true;busy=false;}}
    }
}
