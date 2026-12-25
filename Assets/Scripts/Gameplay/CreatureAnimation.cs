using UnityEngine;
using UnityEngine.AI;
namespace MedusaHorror.Gameplay
{
    public sealed class CreatureAnimation:MonoBehaviour
    {
        Animator animator;NavMeshAgent agent;Vector3 previous;bool dying;
        void Awake(){animator=GetComponent<Animator>();agent=GetComponentInParent<NavMeshAgent>();previous=transform.position;}
        void Update(){if(animator==null||dying)return;float speed=agent!=null&&agent.enabled?agent.velocity.magnitude:Vector3.Distance(previous,transform.position)/Mathf.Max(.001f,Time.deltaTime);previous=transform.position;animator.SetBool("Moving",speed>.15f);}
        public void Attack(){if(animator!=null&&!dying)animator.SetTrigger("Attack");}
        public float DeathDuration {get;private set;}=1.2f;
        public void Die(){
            if(dying)return;
            dying=true;
            if(!animator || !animator.runtimeAnimatorController)return;
            foreach(var clip in animator.runtimeAnimatorController.animationClips){
                string key=clip.name.ToLowerInvariant();
                if(key.Contains("die")||key.Contains("death")||key.Contains("dead"))
                    DeathDuration=Mathf.Max(DeathDuration,clip.length);
            }
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.ResetTrigger("Attack");
            if(animator.HasState(0,Animator.StringToHash("Base Layer.Dead")))
                animator.CrossFadeInFixedTime("Base Layer.Dead",.08f,0,0);
            else animator.SetTrigger("Die");
        }
    }
}
