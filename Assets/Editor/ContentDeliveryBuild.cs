using System;
using System.IO;
using System.Linq;
using MedusaHorror.Core;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MedusaHorror.EditorTools
{
    public static class ContentDeliveryBuild
    {
        public const string Work="E:/UnityProjects/PlayerAnimationWork/ContentDelivery",AssetsRoot="Assets/ContentDelivery";
        [MenuItem("Medusa/资源更新/配置并构建V1")]
        public static void BuildV1()
        {
            Directory.CreateDirectory(Work);Directory.CreateDirectory(AssetsRoot);
            var settings=AddressableAssetSettingsDefaultObject.GetSettings(true);
            settings.BuildRemoteCatalog=true;settings.DisableCatalogUpdateOnStartup=true;
            settings.CatalogRequestsTimeout=5;settings.UniqueBundleIds=true;
            settings.OverridePlayerVersion="supply-demo-1";
            settings.BuildAddressablesWithPlayerBuild=AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
            settings.profileSettings.SetValue(settings.activeProfileId,"Remote.BuildPath","ServerData/[BuildTarget]");
            settings.profileSettings.SetValue(settings.activeProfileId,"Remote.LoadPath","http://127.0.0.1:18765/[BuildTarget]");
            settings.RemoteCatalogBuildPath.SetVariableByName(settings,"Remote.BuildPath");settings.RemoteCatalogLoadPath.SetVariableByName(settings,"Remote.LoadPath");
            settings.AddLabel(ContentDelivery.Label);settings.AddLabel("hospital-supply-local");
            CreateContent(1,false);CreateContent(1,true);
            Group(settings,"Hospital Supply Remote",false);Group(settings,"Hospital Supply Builtin",true);
            AssetDatabase.SaveAssets();
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            if(!string.IsNullOrEmpty(result.Error))throw new Exception(result.Error);
            string state=ContentUpdateScript.GetContentStateDataPath(false);
            File.Copy(state,Work+"/v1_content_state.bin",true);
            Snapshot("v1");File.WriteAllText(Work+"/v1-build.txt","构建V1成功\ncontent_state="+state);
        }
        [MenuItem("Medusa/资源更新/构建V2差异更新")]
        public static void BuildV2()
        {
            CreateContent(2,false);AssetDatabase.SaveAssets();
            var result=ContentUpdateScript.BuildContentUpdate(AddressableAssetSettingsDefaultObject.Settings,Work+"/v1_content_state.bin");
            if(result==null||!string.IsNullOrEmpty(result.Error))throw new Exception(result?.Error??"内容更新失败");
            Snapshot("v2");File.WriteAllText(Work+"/v2-build.txt","使用V1 content_state构建V2差异更新成功");
        }
        static void Group(AddressableAssetSettings settings,string name,bool local)
        {
            var group=settings.FindGroup(name)??settings.CreateGroup(name,false,false,false,null,typeof(BundledAssetGroupSchema),typeof(ContentUpdateGroupSchema));
            var schema=group.GetSchema<BundledAssetGroupSchema>();
            schema.BuildPath.SetVariableByName(settings,local?"Local.BuildPath":"Remote.BuildPath");
            schema.LoadPath.SetVariableByName(settings,local?"Local.LoadPath":"Remote.LoadPath");
            schema.BundleMode=BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            schema.UseAssetBundleCache=true;schema.UseAssetBundleCrc=true;schema.UseAssetBundleCrcForCachedBundles=true;schema.Timeout=5;schema.RetryCount=1;
            group.GetSchema<ContentUpdateGroupSchema>().StaticContent=local;
            foreach(string type in new[]{"model","config"})
            {
                string path=AssetsRoot+"/"+(local?"Builtin":"Remote")+(type=="model"?"Supply.prefab":"Supply.json");
                var entry=settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path),group);
                entry.address="hospital.supply."+type+(local?".local":"");entry.SetLabel(local?"hospital-supply-local":ContentDelivery.Label,true,true);
            }
        }
        static void CreateContent(int version,bool local)
        {
            Directory.CreateDirectory(AssetsRoot);string stem=AssetsRoot+"/"+(local?"Builtin":"Remote")+"Supply";
            var definition=new SupplyDefinition{version="v"+version,title=version==1?"基础医疗补给":"升级医疗补给",description=version==1?"常规应急箱，包含基础处理用品。":"加强防护箱，增加应急处置与照明用品。",items=version==1?new[]{"绷带 × 2","净化剂 × 1"}:new[]{"绷带 × 4","净化剂 × 2","应急照明棒 × 1"}};
            File.WriteAllText(stem+".json",JsonUtility.ToJson(definition,true));AssetDatabase.ImportAsset(stem+".json");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");
            if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,stem+".mat");}
            mat.color=version==1?new Color(.18f,.52f,.46f):new Color(.22f,.38f,.72f);EditorUtility.SetDirty(mat);
            var root=new GameObject("SupplyCaseV"+version);
            try
            {
                Part(root.transform,"Case",Vector3.zero,new Vector3(.65f,.3f,.4f),mat);
                Part(root.transform,"Lid",new Vector3(0,.18f,0),new Vector3(.69f,.07f,.44f),mat);
                if(version==2)Part(root.transform,"ExtraCompartment",new Vector3(.38f,0,0),new Vector3(.14f,.22f,.32f),mat);
                PrefabUtility.SaveAsPrefabAsset(root,stem+".prefab");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        static void Part(Transform parent,string name,Vector3 p,Vector3 s,Material mat)
        {
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name=name;cube.transform.SetParent(parent,false);cube.transform.localPosition=p;cube.transform.localScale=s;cube.GetComponent<Renderer>().sharedMaterial=mat;UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
        }
        static void Snapshot(string version)
        {
            string source="ServerData/StandaloneWindows64",target=Work+"/"+version+"/StandaloneWindows64";Directory.CreateDirectory(target);
            foreach(var f in Directory.GetFiles(source))File.Copy(f,Path.Combine(target,Path.GetFileName(f)),true);
        }
        public static void BuildDemoPlayer()
        {
            BuildPlayer("Player");
        }
        public static void BuildRetryPlayer()
        {
            BuildPlayer("RetryPlayer");
        }
        static void BuildPlayer(string folder)
        {
            Directory.CreateDirectory(AssetsRoot);
            string old=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            var camera=Camera.main;camera.transform.position=new Vector3(0,1,-2);camera.transform.LookAt(new Vector3(0,0,0));camera.backgroundColor=new Color(.08f,.10f,.14f);camera.clearFlags=CameraClearFlags.SolidColor;
            EditorSceneManager.SaveScene(scene,AssetsRoot+"/ContentDeliveryLab.unity");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{AssetsRoot+"/ContentDeliveryLab.unity"},locationPathName=Work+"/"+folder+"/ContentDeliveryLab.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            File.WriteAllText(Work+"/"+(folder=="Player"?"player-build":"retry-player-build")+".txt",report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings);
            if(!string.IsNullOrEmpty(old))EditorSceneManager.OpenScene(old);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("示例客户端构建失败");
        }
    }
}
