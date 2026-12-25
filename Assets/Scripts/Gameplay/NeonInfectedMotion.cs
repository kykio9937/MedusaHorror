using UnityEngine;
using UnityEngine.AI;
namespace MedusaHorror.Gameplay
{
    public sealed class NeonInfectedMotion : MonoBehaviour
    {
        public Animator actor;
        NavMeshAgent agent;
        float until;
        string current;
        void Start()=>agent=GetComponentInParent<NavMeshAgent>();
        void Update()
        {
            if(current=="Death"||Time.time<until||!agent||!agent.enabled)return;
            var speed=agent.velocity.magnitude;
            string next=speed<.15f?"Idle":speed>2.6f?"Run":"Walk";
            if(next!=current||(!actor.IsInTransition(0)&&!actor.GetCurrentAnimatorStateInfo(0).loop&&actor.GetCurrentAnimatorStateInfo(0).normalizedTime>=.98f))Play(next);
        }
        public void Attack(){if(current!="Death"){Play("Attack");until=Time.time+.9f;}}
        public void Die()=>Play("Death");
        void Play(string next){current=next;actor.CrossFadeInFixedTime(next,.1f,0,0);}
    }
}
