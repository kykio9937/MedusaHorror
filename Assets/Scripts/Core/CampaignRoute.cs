using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Gameplay;

namespace MedusaHorror.Core
{
    public static class CampaignRoute
    {
        public const string City = "W2_Stronghold";
        public const string Trial = "W1_Hospital";
        public const string Wild = "W2_Wasteland";
        public static string ResolveScene(string scene)=>scene==Wild?City:scene;
        public const string Station = "W3_Subway";
        public const int StationLevel = 20;
        public static string PreviousScene { get; private set; }
        public static bool ReturnFromTrial { get; private set; }

        public static bool CanTravel(string source, string target, out string reason)
        {
            reason = "";
            if(CheckpointSystem.Restoring)return true;
            if(source=="W4_NeonStreet"&&(target==City||target=="W5_AlienGate")&&TransitJourney.Destination==target&&TransitJourney.HasTicket&&TrainRide.Instance&&TrainRide.Instance.Riding)return true;
            if(source=="W4_NeonStreet"&&target==Station)return true;
            if(source==Station&&target==City&&(!TransitJourney.HasTicket||TransitJourney.Destination!=City))
                reason="返回堡垒需要购买200信用点车票，请前往列车入口。";
            if((source=="W4_NeonStreet"||source=="W5_AlienGate")&&target!=Station&&target!=source&&target!="MainMenu")
                reason="请先返回列车中转站，再购票前往其他地区。";
            if (target == Station && Progression.Level < StationLevel&&!FortressSiege.TransitUnlocked)
                reason = "交通门需要达到 20 级 · 当前 " + Progression.Level + " 级";
            if (target == Station && SaveSystem.Data.fortressOutcome == 3)
                reason = "堡垒交通装置已经毁坏，请在村庄收集组件并重建传送门。";
            if ((target == "W4_NeonStreet" || target == "W5_AlienGate") && source != Station && source != "MainMenu" && source != target)
                reason = "远行需要从列车中转站选择目的地。";
            if (target == Trial && source != City && source != "MainMenu" && source != Trial)
                reason = "试炼入口位于荒原堡垒，先返回主城。";
            if (target == City && source == Trial && !SaveSystem.Data.hospitalTrainingPassed)
                reason = "先找到医院的出口。";
            return reason.Length == 0;
        }

        public static void BeginTravel(string source, string target)
        {
            PreviousScene = source;
            ReturnFromTrial = source == Trial && target == City;
            if(ReturnFromTrial)Inventory.RemoveCompletedTasks(id=>id.StartsWith("hospital_clue_")||id=="key_锈蚀钥匙");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { PreviousScene = null; ReturnFromTrial = false; }

        public static void Apply(Scene scene)
        {
            bool trainArrival=TransitJourney.CompleteArrival(scene.name);
            if(scene.name==Station)StationExperience.Ensure();
            if(scene.name=="W4_NeonStreet")NeonExperience.Ensure();
            if(trainArrival&&scene.name=="W4_NeonStreet")
                new GameObject("NeonTrainArrival").AddComponent<NeonTrainArrival>();
            MedusaHorror.Player.PlayerViewMode.ResetForScene();
            if(scene.name==Trial)HospitalExploration.Reset();
            CheckpointSystem.Attach();
            if (scene.name == "W0_Base")
            {
                foreach(var portal in Object.FindObjectsOfType<BasePortal>())portal.gameObject.SetActive(false);
                foreach(var portal in Object.FindObjectsOfType<ExitPortal>())portal.gameObject.SetActive(false);
            }
            if (scene.name == Trial)
            {
                // 序章不能通过旧基地符文提前看到外界。
                foreach (var portal in Object.FindObjectsOfType<BasePortal>()) portal.gameObject.SetActive(false);
                foreach (var portal in Object.FindObjectsOfType<ExitPortal>()) portal.nextSceneOverride = City;
                if (Object.FindObjectOfType<TrialAwakening>() == null) new GameObject("TrialAwakening").AddComponent<TrialAwakening>();
            }
            if (scene.name == Wild)
            {
                foreach (var portal in Object.FindObjectsOfType<BasePortal>()) portal.targetScene = City;
                foreach (var portal in Object.FindObjectsOfType<ExitPortal>()) portal.nextSceneOverride = City;
            }
            if (scene.name == "W4_NeonStreet" || scene.name == "W5_AlienGate")
            {
                foreach (var portal in Object.FindObjectsOfType<ExitPortal>()) portal.nextSceneOverride = Station;
                foreach (var portal in Object.FindObjectsOfType<BasePortal>()) portal.targetScene = Station;
            }
            if (scene.name == Station)
                foreach (var portal in Object.FindObjectsOfType<BasePortal>()) portal.targetScene = City;
        }
    }
}
