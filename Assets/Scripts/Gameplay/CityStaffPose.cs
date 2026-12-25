using UnityEngine;
namespace MedusaHorror.Gameplay
{
    // 不移动交互胶囊。用第一次站姿采样校准各人物模型的足底和身高。
    [RequireComponent(typeof(Animator))]
    public sealed class CityStaffPose : MonoBehaviour
    {
        int frames;
        void LateUpdate()
        {
            if(++frames < 3) return;
            var animator = GetComponent<Animator>();
            if (!animator.isHuman || !animator.isInitialized) return;
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if(!left || !right || !head || !transform.parent) { enabled=false; return; }
            float height = head.position.y - Mathf.Min(left.position.y,right.position.y);
            if (height < .35f) return;
            if(height<1.42f || height>1.75f)transform.localScale *= 1.55f / height;
            transform.position += Vector3.up * (transform.parent.position.y+.095f-Mathf.Min(left.position.y,right.position.y));
            enabled=false;
        }
    }
}
