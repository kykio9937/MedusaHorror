using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using MedusaHorror.Core;
using MedusaHorror.Player;

namespace MedusaHorror.Gameplay
{
    [DefaultExecutionOrder(20000)]
    public sealed class PlayerDeathPresentation : MonoBehaviour
    {
        PlayableGraph graph;
        AnimationPlayableOutput output;
        AnimationClipPlayable fall;
        Transform lens, model;
        float baseY;
        Transform headBone;
        public float HeadClearance {get; private set;}

        Vector3 initial, ground;
        Quaternion facing;
        float elapsed, duration;
        bool stone;

        public static float Play(Transform player, PlayerDeathCause cause)
        {
            if(!player)return 1.2f;
            var shot=player.gameObject.AddComponent<PlayerDeathPresentation>();
            return shot.Begin(cause==PlayerDeathCause.Petrify);
        }

        float Begin(bool petrified)
        {
            stone=petrified;
            foreach(var component in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(component is MeleeWeapon || component is PlayerAnimRig || component is PlayerIKRig ||
                   component is MeleeSwingBody || component is AphroditePoseFixer || component is WeaponLoadout)
                {
                    component.StopAllCoroutines();
                    component.enabled=false;
                }
            }
            Animator actor=null;
            foreach(var a in GetComponentsInChildren<Animator>())
                if(a.isHuman){actor=a;break;}
            var rig=GetComponentInChildren<PlayerAnimRig>(true);
            if(actor && rig && actor.transform!=transform){
                model=actor.transform;
                baseY=rig.modelRootYOffset;
            }
            if(actor) headBone=actor.GetBoneTransform(HumanBodyBones.Head);
            if(stone)
            {
                if(actor)actor.speed=0;
                return 1.25f;
            }
            GetComponent<PlayerPetrify>()?.StopExposure();
            duration=1.45f;
            if(PlayerViewMode.IsFirstPerson && Camera.main)
            {
                lens=Camera.main.transform;
                initial=lens.position;
                facing=lens.rotation;
                ground=initial;
                ground.y=transform.position.y+.38f;
                if(Physics.Raycast(initial,Vector3.down,out var hit,2.6f,~(1<<gameObject.layer),QueryTriggerInteraction.Ignore))
                    ground.y=Mathf.Max(ground.y,hit.point.y+.32f);
            }
            var clip=System.Array.Find(Resources.LoadAll<AnimationClip>("CombatFall"),a=>a.humanMotion&&!a.name.StartsWith("__"));
            if(!actor || !clip){Debug.LogError("缺少人形角色或倒地动作");return duration;}
            graph=PlayableGraph.Create("CombatFall");
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            actor.applyRootMotion=false;
            graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
            fall=AnimationClipPlayable.Create(graph,clip);
            fall.SetApplyFootIK(false);
            fall.SetSpeed(0);
            output=AnimationPlayableOutput.Create(graph,"Death",actor);
            output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
            output.SetSortingOrder(950);
            output.SetSourcePlayable(fall);
            output.SetWeight(0);
            graph.Play();
            Debug.Log("[Death] "+actor.name+" "+clip.name+" duration="+clip.length);
            return duration+.12f;
        }

        void LateUpdate()
        {
            // 战斗驱动停用后仍需保持模型相对碰撞胶囊的高度。
            if(model)model.SetLocalPositionAndRotation(Vector3.up*baseY,Quaternion.identity);
            if(headBone) HeadClearance=headBone.position.y-transform.position.y;
            if(stone || !GameFlow.Instance || GameFlow.Instance.IsRunning)return;
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01(elapsed/duration);
            if(graph.IsValid()){
                output.SetWeight(Mathf.SmoothStep(0,1,elapsed/.14f));
                fall.SetTime(t*(fall.GetAnimationClip().length-.001f));

            }
            if(lens){
                float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.86f,t));
                lens.SetPositionAndRotation(Vector3.Lerp(initial,ground,k),
                    facing*Quaternion.Euler(13*Mathf.Sin(t*Mathf.PI),0,57*k));
            }
        }
        void OnDestroy(){if(graph.IsValid())graph.Destroy();}
    }
}
