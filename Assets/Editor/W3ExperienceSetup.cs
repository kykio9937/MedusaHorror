using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;

namespace MedusaHorror.EditorTools
{
    [InitializeOnLoad] public static class W3ExperienceSetup
    {
        static W3ExperienceSetup(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string path="Temp/W3ExperienceCommand.txt";
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(path))return;
            string command=File.ReadAllText(path).Trim();File.Delete(path);
            try
            {
                if(command=="verify"&&!EditorApplication.isPlaying)W3ExperienceValidation.Start();
                else if(command=="audit"&&!EditorApplication.isPlaying)AuditFloor();
                else if(command=="build"&&!EditorApplication.isPlaying)BuildWarningValidation.Build();
            }catch(System.Exception e){Debug.LogException(e);}
        }
        public const string Work="E:/UnityProjects/PlayerAnimationWork/W3Experience";
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Resources/Transit");Directory.CreateDirectory(Work);
            Copy("Assets/Dark City 2/Subway/Prefabs/Subway_Terminal1A.prefab","DispatchTerminal",1.25f);
            Copy("Assets/Dark City 2/Assets/Prefabs/Street Props/Terminal_01.prefab","RelayTerminal",1.0f);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");
                var player=Object.FindObjectOfType<ThirdPersonController>();var board=Object.FindObjectOfType<TrainBoardPoint>();
                File.WriteAllText(Work+"/scene-audit.txt","player="+player.transform.position+" board="+board.transform.position+" return="+board.stationReturn+"\n"+
                    string.Join("\n",System.Array.ConvertAll(scene.GetRootGameObjects(),r=>r.name+" "+r.transform.position)));
            }finally{if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);}
        }
        public static void AuditFloor()
        {
            Directory.CreateDirectory(Work);string old=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");Physics.SyncTransforms();var report=new System.Text.StringBuilder();
                foreach(var p in new[]{new Vector3(0,0,2),new Vector3(2.5f,.3f,6),new Vector3(1.2f,0,4.1f)})
                {
                    report.AppendLine("POINT "+p);
                    foreach(var h in Physics.RaycastAll(p+Vector3.up*4,Vector3.down,20,~0,QueryTriggerInteraction.Ignore))report.AppendLine("HIT "+h.collider.name+" "+h.point+" layer="+h.collider.gameObject.layer);
                    foreach(var r in Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.bounds.Contains(new Vector3(p.x,r.bounds.center.y,p.z))&&r.bounds.min.y<2&&r.bounds.max.y>-.5f).Take(18))
                        report.AppendLine("RENDER "+r.name+" "+r.bounds+" colliders="+r.GetComponents<Collider>().Length+" layer="+r.gameObject.layer);
                }
                File.WriteAllText(Work+"/floor-audit.txt",report.ToString());
            }finally{if(!string.IsNullOrEmpty(old))EditorSceneManager.OpenScene(old);}
        }
        static void Copy(string source,string name,float height)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(prefab==null)throw new System.Exception("找不到地铁终端素材："+source);
            var root=new GameObject(name);
            try
            {
                var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
                foreach(var c in model.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
                var rs=model.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                model.transform.localScale*=height/Mathf.Max(.01f,bounds.size.y);
                bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,height*.5f,0);collider.size=new Vector3(.65f,height,.5f);
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Transit/"+name+".prefab");
            }finally{Object.DestroyImmediate(root);}
        }
    }
}
