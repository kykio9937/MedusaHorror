using UnityEngine;
namespace MedusaHorror.Gameplay {
 public sealed class SpecimenMotion:MonoBehaviour {
 public Animator actor;
 public MedusaBoss boss;
 Vector3 previous;
 string state;
 bool awakeOnce;
 int pulse;
 float hold;
 void Start(){previous=boss.transform.position;}
 void LateUpdate(){
 if(!boss||!actor||state=="Death")return;
 float speed=(boss.transform.position-previous).magnitude/Mathf.Max(.001f,Time.deltaTime);
 previous=boss.transform.position;
 if(boss.IsDead){Play("Death");return;}
 if(boss.IsAwake&&!awakeOnce){awakeOnce=true;Play("Scream");hold=Time.time+.8f;return;}
 if(boss.PulseCount!=pulse){pulse=boss.PulseCount;Strike();}
 if(Time.time>=hold)Play(!boss.IsAwake||speed<.15f?"Idle":speed>2.6f?"Run":"Walk");
 }
 public void Strike(){if(!boss||boss.IsDead)return;Play("Attack");hold=Time.time+.9f;}
 void Play(string next){
 if(state==next){
     var current=actor.GetCurrentAnimatorStateInfo(0);
     if(actor.IsInTransition(0)||current.loop||current.normalizedTime<.98f)return;
 }
 state=next;actor.CrossFadeInFixedTime(next,.12f,0,0);

 }
 }
}
