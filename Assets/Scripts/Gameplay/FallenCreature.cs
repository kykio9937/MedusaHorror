using UnityEngine;
namespace MedusaHorror.Gameplay
{
    // 无骨骼的程序化敌人从脚底向后倒下。
    public sealed class FallenCreature : MonoBehaviour
    {
        Quaternion initial;
        float elapsed;
        void Awake(){initial=transform.rotation;Destroy(gameObject,1.75f);}
        void LateUpdate(){
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/.68f);
            transform.rotation=initial*Quaternion.Euler(-86*t*t,0,9*t);
        }
    }
}
