using System;
using System.IO;
using UnityEditor;

namespace MedusaHorror.EditorTools
{
    [InitializeOnLoad]
    public static class CampaignArtValidation
    {
        const string Key="Medusa.CampaignArtValidation";
        static CampaignArtValidation(){EditorApplication.update+=Tick;}
        public static void RunAnimation()
        {
            SessionState.SetBool(Key,true);
            SessionState.SetString(Key+".kind","animation");
            FirstPersonAnimationValidation.Start();
        }
        public static void RunStation()
        {
            SessionState.SetBool(Key,true);SessionState.SetString(Key+".kind","station");W3ExperienceValidation.Start();
        }
        static void Tick()
        {
            bool station=SessionState.GetString(Key+".kind","")=="station";
            if(!SessionState.GetBool(Key,false)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||SessionState.GetBool(station?"Medusa.W3Experience":"Medusa.KeyframeCheck",false))return;
            SessionState.SetBool(Key,false);
            string path=station?W3ExperienceSetup.Work+"/result.txt":"E:/UnityProjects/PlayerAnimationWork/KeyframeCheck/result.txt";
            bool pass=File.Exists(path)&&File.ReadAllText(path).Contains("错误=0");
            EditorApplication.Exit(pass?0:1);
        }
    }
}
