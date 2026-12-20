using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.UI;
namespace MedusaHorror.Gameplay
{
    /// <summary>保安队10级战术观察训练，位于W0训练场；医院始终第一人称。</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CombatViewTraining : MonoBehaviour, IInteractable
    {
        public const int RequiredLevel = 10;
        public static bool ThirdPersonAllowed => MedusaHorror.Player.PlayerViewMode.ThirdPersonAllowed;
        public string Hint => SaveSystem.Data.thirdPersonTrainingUnlocked ? "战术观察训练 · 已完成" : Progression.Level < RequiredLevel ? "保安队战术训练 · 10 级开放（当前 " + Progression.Level + " 级）" : "保安队战术训练 · 练习切换视角";
        public bool CanInteract => !DialogueSystem.IsOpen && !SceneLoader.IsLoading;
        public void Interact()
        {
            if (SceneManager.GetActiveScene().name != "W0_Base") return;
            if (SaveSystem.Data.thirdPersonTrainingUnlocked) { LootToast.Show("第三人称已解锁，按 T 切换。刀枪都能使用两种视角。"); return; }
            if (Progression.Level < RequiredLevel) { LootToast.Show(Hint); return; }
            DialogueSystem.Ensure().Play("保安队 · 射击教官", new[]
            {
                "你已经有了一些实战经验。今天学习从更广的视角判断自己的位置、身后的空间和敌人的包围路线。",
                "按 T 切换视角，切换武器时保留你的视角。",
                "按 2 或 3 选择枪械，右键瞄准。"
            }, Complete);
        }
        static void Complete()
        {
            if (SaveSystem.Data.thirdPersonTrainingUnlocked || Progression.Level < RequiredLevel || SceneManager.GetActiveScene().name != "W0_Base") return;
            SaveSystem.Data.thirdPersonTrainingUnlocked = true; SaveSystem.Save();
            StoryBanner.Show("战术观察训练完成", "第三人称已解锁 · 按 T 切换视角 · 刀枪均可用", 5);
        }
    }
}
