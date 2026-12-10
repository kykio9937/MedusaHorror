using UnityEngine;
using UnityEngine.AI;
namespace MedusaHorror.Gameplay
{
    public sealed class CreatureAnimation:MonoBehaviour
    {
        Animator animator;NavMeshAgent agent;Vector3 previous;bool dying;
        void Start(){animator=GetComponent<Animator>();agent=GetComponentInParent<NavMeshAgent>();previous=transform.position;}
        void Update(){if(animator==null||dying)return;float speed=agent!=null&&agent.enabled?agent.velocity.magnitude:Vector3.Distance(previous,transform.position)/Mathf.Max(.001f,Time.deltaTime);previous=transform.position;animator.SetBool("Moving",speed>.15f);}
        public void Attack(){if(animator!=null&&!dying)animator.SetTrigger("Attack");}
        public void Die(){dying=true;if(animator!=null)animator.SetTrigger("Die");}
    }
}
