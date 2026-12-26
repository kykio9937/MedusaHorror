using UnityEngine;
using MedusaHorror.UI;

namespace MedusaHorror.Gameplay
{
    /// <summary>W5 求援信号调查点。只负责一次性提示，不改变返程门禁。</summary>
    public sealed class W5SignalBeacon : MonoBehaviour, IInteractable
    {
        bool investigated;

        public string Hint => investigated ? "信号记录已读取" : "调查求援信号";
        public bool CanInteract => !investigated;

        public void Interact()
        {
            if (investigated) return;
            investigated = true;
            StoryBanner.Show("求援信号 · 三短一长", "信号来自轨道上方。记录里出现了一个未登记的中继站坐标。", 5f);
        }
    }
}
