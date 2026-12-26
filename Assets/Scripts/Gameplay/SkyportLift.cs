using System.Collections;
using UnityEngine;
using MedusaHorror.Player;
using MedusaHorror.Core;
namespace MedusaHorror.Gameplay
{
    public sealed class SkyportLift : MonoBehaviour, IInteractable
    {
        public Transform cabin, left, right;
        public SkyportLift opposite;
        public bool upper;
        public float travelSeconds=4.5f;
        public bool Moving {get;private set;}
        public string Hint=>upper?"观景电梯 · 前往地面到达厅":"观景电梯 · 前往空轨站台";
        public static SkyportLift Active {get;private set;}
        public bool CanInteract=>cabin && left && right && opposite && opposite.left && opposite.right
            && !Active && !Moving && !opposite.Moving && !SceneLoader.IsLoading;
        public Vector3 Landing=>transform.position+Vector3.forward*2.6f-Vector3.up*1.05f;
        public void Interact()
        {
            var p=FindObjectOfType<ThirdPersonController>();
            if(!CanInteract||!p||!p.enabled||InputReader.blocked||!p.TryGetComponent<CharacterController>(out var controller)||!controller.enabled)return;
            StartCoroutine(Ride(p));
        }
        IEnumerator Slide(float from,float to,float seconds,System.Action<float> step)
        {
            for(float t=0;t<seconds;t+=Time.deltaTime){
                step(Mathf.SmoothStep(from,to,t/seconds));yield return null;
            }
            step(to);
        }
        IEnumerator Door(bool open)
        {
            var a=left.position;var b=right.position;
            yield return Slide(0,open?1.95f:-1.95f,.55f,x=>{left.position=a+Vector3.right*x;right.position=b-Vector3.right*x;});
        }
        IEnumerator Ride(ThirdPersonController p)
        {
            Moving=true;Active=this;
            var cc=p.GetComponent<CharacterController>();
            var start=Landing-Vector3.forward*5.6f;
            var end=opposite.Landing-Vector3.forward*5.6f;
            var original=p.transform.position;
            float yaw=p.transform.eulerAngles.y;
            var offset=new Vector3(0,.12f,0);
            cabin.position=start-offset;
            var a=left.position;var b=right.position;var c=opposite.left.position;var d=opposite.right.position;
            p.enabled=false;cc.enabled=false;
            bool arrived=false;
            try{
                AudioDirector.Instance?.Play(SfxId.DoorOpen,.7f,1);
                yield return Door(true);
                yield return Slide(0,1,.9f,t=>p.transform.position=Vector3.Lerp(original,start,t));
                yield return Door(false);
                yield return Slide(0,1,travelSeconds,t=>{
                    p.transform.position=Vector3.Lerp(start,end,t);
                    cabin.position=p.transform.position-offset;
                    p.SetYaw(Mathf.LerpAngle(yaw,0,Mathf.SmoothStep(0,1,t*2)));
                });
                arrived=true;
                yield return opposite.Door(true);
                yield return Slide(0,1,.9f,t=>p.transform.position=Vector3.Lerp(end,opposite.Landing,t));
                yield return opposite.Door(false);
            }finally{
                if(left&&opposite){left.position=a;right.position=b;opposite.left.position=c;opposite.right.position=d;}
                if(p&&cc){
                    p.transform.position=arrived?opposite.Landing:Landing;
                    p.ResetVerticalMotion();cc.enabled=true;p.enabled=true;
                }
                Moving=false;Active=null;
            }
        }
    }
}
