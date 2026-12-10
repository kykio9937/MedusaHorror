using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MedusaHorror.Gameplay;

public static class W2ScenePlacementSetup
{
    const string Scene="Assets/Scenes/W2_Stronghold.unity";
    const string Art="Assets/Art/RealisticFortress/ScenePortals";
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
    [MenuItem("Medusa/W2/将传送门外观保存到场景")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("请退出运行后再保存场景外观。");
        var active=EditorSceneManager.GetActiveScene();
        if(active.isDirty)throw new Exception("当前场景有未保存修改，请先保存。");
        Directory.CreateDirectory(Art);AssetDatabase.Refresh();
        File.Copy(Scene,Work+"/W2_场景常显前_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        var scene=EditorSceneManager.OpenScene(Scene);var report=new StringBuilder();
        var frames=UnityEngine.Object.FindObjectsOfType<PortalFrame>(true);
        foreach(var frame in frames)
        {
            var position=frame.transform.position;var rotation=frame.transform.rotation;var scale=frame.transform.localScale;
            frame.Build();
            var model=frame.transform.Find("PortalFrameModel");if(model==null)throw new Exception("传送门模型生成失败："+frame.name);
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))PersistMaterials(renderer);
            var film=frame.transform.Find("PortalEnergyFilm");if(film!=null)PersistMaterials(film.GetComponent<Renderer>());
            if(frame.transform.position!=position||frame.transform.rotation!=rotation||frame.transform.localScale!=scale)throw new Exception("生成过程改变了用户位置");
            report.AppendLine("场景常显 "+frame.name+" "+position);
            EditorUtility.SetDirty(frame);
        }
        foreach(var captain in UnityEngine.Object.FindObjectsOfType<GuardCaptain>(true))
        {captain.preserveScenePlacement=true;EditorUtility.SetDirty(captain);report.AppendLine("队长保留手动位置/朝向 "+captain.name);}
        foreach(var npc in UnityEngine.Object.FindObjectsOfType<NpcQuestGiver>(true))
        {npc.lockPosition=false;npc.faceTo=null;EditorUtility.SetDirty(npc);foreach(var anim in npc.GetComponentsInChildren<Animator>(true)){anim.applyRootMotion=false;EditorUtility.SetDirty(anim);}report.AppendLine("NPC场景常显 "+npc.name);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        // Reload to prove the material/texture and object references survive serialization.
        scene=EditorSceneManager.OpenScene(Scene);frames=UnityEngine.Object.FindObjectsOfType<PortalFrame>(true);
        foreach(var frame in frames)
        {
            int models=frame.transform.Cast<Transform>().Count(t=>t.name=="PortalFrameModel");
            int films=frame.transform.Cast<Transform>().Count(t=>t.name=="PortalEnergyFilm");
            if(models!=1||films!=1)throw new Exception("场景门框/能量膜重复或丢失："+frame.name);
            frame.Build();frame.Build();
            if(frame.transform.Cast<Transform>().Count(t=>t.name=="PortalFrameModel")!=1||frame.transform.Cast<Transform>().Count(t=>t.name=="PortalEnergyFilm")!=1)throw new Exception("重复生成传送门："+frame.name);
            foreach(var r in frame.GetComponentsInChildren<Renderer>(true))foreach(var mat in r.sharedMaterials)if(mat==null)throw new Exception("保存后传送门材质丢失："+frame.name);
        }
        report.AppendLine("重新打开场景及重复Build检查通过，传送门="+frames.Length+"，NPC="+UnityEngine.Object.FindObjectsOfType<NpcQuestGiver>(true).Length);
        File.WriteAllText(Work+"/W2场景常显验收.txt",report.ToString());
    }
    static void PersistMaterials(Renderer renderer)
    {
        if(renderer==null)return;var slots=renderer.sharedMaterials;
        for(int i=0;i<slots.Length;i++)
        {
            var source=slots[i];if(source==null||AssetDatabase.Contains(source))continue;
            var material=new Material(source);
            foreach(var property in material.GetTexturePropertyNames())
            {
                var texture=material.GetTexture(property);if(texture==null||AssetDatabase.Contains(texture))continue;
                var copy=UnityEngine.Object.Instantiate(texture);copy.name=texture.name;
                AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(Art+"/"+texture.name+".asset"));material.SetTexture(property,copy);
            }
            AssetDatabase.CreateAsset(material,AssetDatabase.GenerateUniqueAssetPath(Art+"/"+material.name+".mat"));slots[i]=material;
        }
        renderer.sharedMaterials=slots;EditorUtility.SetDirty(renderer);
    }
}
