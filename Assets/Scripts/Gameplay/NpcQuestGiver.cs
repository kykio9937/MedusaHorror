using UnityEngine;
using MedusaHorror.Core;

namespace MedusaHorror.Gameplay
{
    /// <summary>
    /// NPC 任务发布者：靠近按 F 依次「接任务 → 查进度 → 交任务领奖」。
    /// 任务定义在 Awake 时注册进 QuestSystem，进度与领奖状态存进存档。
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcQuestGiver : MonoBehaviour, IInteractable
    {
        [Header("任务定义")]
        public QuestDef def = new QuestDef();

        [Header("朝向")]
        [Tooltip("NPC 默认面向的目标；留空则保持摆放朝向")]
        public Transform faceTo;

        [Header("站位")]
        [Tooltip("锁死 NPC 位置，防止动画 root motion 把人带跑")]
        public bool lockPosition = true;

        Vector3 _lockPos;
        Transform listener;
        float until;
        bool Offered=>listener && Time.unscaledTime<until &&
            (listener.position-transform.position).sqrMagnitude<12.25f && !QuestSystem.Accepted(def.id);
        void OnDisable(){listener=null;}

        void Awake()
        {
            _lockPos = transform.position;
            if (gameObject.scene.name == "W4_NeonStreet" && def.id == "w4_home_light"
                && !GetComponent<CapsuleCollider>())
            {
                var interaction = gameObject.AddComponent<CapsuleCollider>();
                interaction.isTrigger = true;
                interaction.center = Vector3.up * .85f;
                interaction.height = 1.7f;
                interaction.radius = .36f;
            }
            if(gameObject.scene.name=="W2_Stronghold"||gameObject.scene.name=="W4_NeonStreet"||gameObject.scene.name=="W5_AlienGate")
                def.requires="";
            if (string.IsNullOrEmpty(def.id))
                def.id = gameObject.name + "_" + Mathf.Abs(GetInstanceID());
            QuestSystem.Register(def);
            if (faceTo != null) Face(faceTo.position);
        }

        void LateUpdate()
        {
            if(listener&&!Offered)listener=null;
            if (lockPosition && transform.position != _lockPos)
                transform.position = _lockPos;
        }

        void Face(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        public string Hint
        {
            get
            {
                if (QuestSystem.Claimed(def.id)) return def.npcName + "（已交付）";
                if (!QuestSystem.Accepted(def.id))
                {
                    if (!QuestSystem.CanAccept(def.id))
                        return "需要先完成「" + QuestSystem.RequiresTitle(def.id) + "」";
                    return Offered?"接取可选委托 · "+def.title:"交谈 · "+def.npcName;
                }
                if (QuestSystem.Ready(def.id)) return "交付 · " + def.title;
                return "查看进度 · " + def.title;
            }
        }

        public bool CanInteract { get { return !DialogueSystem.IsOpen&&!SceneLoader.IsLoading; } }

        public void Interact()
        {
            var audio = AudioDirector.Instance;
            if (audio != null) audio.PlayAt(SfxId.UiClick, transform.position, 0.7f, 1f);

            if (DialogueSystem.IsOpen) return;
            if(Offered){listener=null;ResolveQuest();return;}
            if(!QuestSystem.Accepted(def.id)&&QuestSystem.CanAccept(def.id)){
                DialogueSystem.Ensure().Play(def.npcName,BuildLines(),()=>{
                    var player=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
                    listener=player?player.transform:null;
                    until=Time.unscaledTime+12;
                    LootToast.Show("再按 F 接取 · "+def.title+"　离开可略过");
                });
                return;
            }
            DialogueSystem.Ensure().Play(def.npcName, BuildLines(), ResolveQuest);
        }

        /// <summary>按任务状态生成对白：未接 / 进行中 / 可交付 / 已交付。</summary>
        string[] BuildLines()
        {
            if (QuestSystem.Claimed(def.id))
            {
                return new[]
                {
                    "「" + def.title + "」已经结了，谢了。",
                    "前面还有更麻烦的东西，别掉以轻心。"
                };
            }
            if (!QuestSystem.Accepted(def.id))
            {
                if (!QuestSystem.CanAccept(def.id))
                {
                    return new[]
                    {
                        "先完成「" + QuestSystem.RequiresTitle(def.id) + "」，再来找我。",
                        "那件事不了结，我这边的门开不了。"
                    };
                }
                return new[]
                {
                    "你看起来还能走，那就好。",
                    def.desc,
                    "「" + def.title + "」交谈后再按 F 接取，也可直接离开。"
                };
            }
            if (QuestSystem.Ready(def.id))
            {
                return new[]
                {
                    "你做到了？",
                    "让我看看……嗯，「" + def.title + "」确实完成了。"
                };
            }
            return new[]
            {
                "「" + def.title + "」还没完。",
                "当前进度 " + QuestSystem.Progress(def.id) + "/" + def.need + "。"
            };
        }

        /// <summary>对话结束后执行实际的任务逻辑（接取 / 交付 / 查看进度）。</summary>
        void ResolveQuest()
        {
            var audio = AudioDirector.Instance;

            if (!QuestSystem.Accepted(def.id))
            {
                if (!QuestSystem.CanAccept(def.id))
                {
                    LootToast.Show("「" + def.npcName + "」：先完成「" + QuestSystem.RequiresTitle(def.id) + "」，再来找我。");
                    return;
                }
                QuestSystem.Accept(def.id);
                LootToast.Show("「" + def.npcName + "」：" + def.desc);
                return;
            }

            if (QuestSystem.Ready(def.id))
            {
                if (QuestSystem.Claim(def.id))
                {
                    var reward = "+" + def.rewardCoins + " 信用点 · 经验 +" + def.rewardXp;
                    if (def.rewardSpeed > 0f) reward += " · 移速 +" + Mathf.RoundToInt(def.rewardSpeed * 100f) + "%";
                    if (def.rewardDamage > 0f) reward += " · 攻击 +" + Mathf.RoundToInt(def.rewardDamage * 100f) + "%";
                    if (def.rewardPetrify > 0f) reward += " · 石化抗性 +" + Mathf.RoundToInt(def.rewardPetrify * 100f) + "%";
                    LootToast.Show("任务完成：" + def.title + " · " + reward);
                    if (audio != null) audio.PlayAt(SfxId.Pickup, transform.position, 0.9f, 1.15f);
                }
                return;
            }

            LootToast.Show(def.title + " · 进度 " + QuestSystem.Progress(def.id) + "/" + def.need);
        }
    }
}
