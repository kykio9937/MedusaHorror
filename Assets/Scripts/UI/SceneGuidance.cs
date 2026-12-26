using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Gameplay;
namespace MedusaHorror.UI
{
    public static class SceneGuidance
    {
        public static void Enter(Scene scene)
        {
            string title,sub;
            switch(scene.name)
            {
                case "W2_Stronghold":title="荒原堡垒";sub="高墙之内 · 保安队驻地";break;
                case "W0_Base":title="保安队训练场";sub="近战练习 / 战术观察训练";break;
                case "W1_Hospital":
                    if(MedusaHorror.Core.CheckpointSystem.Duel){title="七号隔离舱";sub="核心实验室 · 击败守望者";break;}
                    title="最后一名幸存者";sub="序章 · 医疗隔离区";break;
                case "W2_Wasteland":title="旧村庄";sub="野外探索 · 旧村庄与荒原村道";break;
                case "W3_Subway":title="列车中转站";sub="查看线路 · 选择目的地 · 留意车内广播";break;
                case "W4_NeonStreet":title="霓虹街区";sub="自由探索与生存 · 搜集整备 · 可选委托";break;
                case "W5_AlienGate":title="异星之门";sub="高风险探索 · 可调查星门或返回中转站";break;
                default:StoryBanner.Clear();return;
            }
            StoryBanner.EnterScene(scene.name,title,sub);
            if(scene.name!="W1_Hospital" || MedusaHorror.Core.CheckpointSystem.Duel || MedusaHorror.Core.CheckpointSystem.Restoring)return;
            foreach(var pickup in Object.FindObjectsOfType<W1ObjectivePickup>())
            {
                var notice=pickup.GetComponent<ProximityNotice>();if(notice!=null)continue;
                notice=pickup.gameObject.AddComponent<ProximityNotice>();notice.radius=5;
                notice.title=pickup.label.Contains("钥匙")?"值班室":pickup.label.Contains("门禁")?"检查室":pickup.label.Contains("阀门")?"药房":pickup.label.Contains("保险")?"物资库":"手术室";
                notice.description="寻找线索："+pickup.label+"。靠近并用准星对准后，按 F 拾取。";
            }
        }
    }
}
