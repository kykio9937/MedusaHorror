using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;

namespace MedusaHorror.EditorTools
{
    [InitializeOnLoad] public static class W4ExperienceSetup
    {
        public const string Work="E:/UnityProjects/PlayerAnimationWork/W4Experience";
        static W4ExperienceSetup(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string path="Temp/W4ExperienceCommand.txt";
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(path))return;
            string cmd=File.ReadAllText(path).Trim();File.Delete(path);
            try{if(cmd=="audit"&&!EditorApplication.isPlaying)Audit();else if(cmd=="verify"&&!EditorApplication.isPlaying)W4ExperienceValidation.Start();}
            catch(System.Exception e){Debug.LogException(e);}
        }
        public static void Audit()
        {
            string original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            Directory.CreateDirectory(Work);
            var report=new StringBuilder();
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/W4_NeonStreet.unity");Physics.SyncTransforms();
                var player=Object.FindObjectOfType<ThirdPersonController>();report.AppendLine("PLAYER "+player.transform.position);
                foreach(var m in Object.FindObjectsOfType<MonoBehaviour>().Where(m=>m is IInteractable||m is BasePortal||m is Monster))report.AppendLine(m.GetType().Name+" "+m.name+" "+m.transform.position);
                NavMesh.SamplePosition(player.transform.position,out var start,5,NavMesh.AllAreas);
                for(int z=-65;z<=30;z+=7)for(int x=-27;x<=0;x+=3)
                {
                    if(!NeonExperience.FindFloor(new Vector3(x,1,z),out var floor))continue;
                    if(!NavMesh.SamplePosition(floor,out var end,2,NavMesh.AllAreas))continue;
                    var path=new NavMeshPath();NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path);
                    if(path.status!=NavMeshPathStatus.PathComplete)continue;
                    if(Physics.CheckCapsule(floor+Vector3.up*.55f,floor+Vector3.up*1.6f,.4f,~0,QueryTriggerInteraction.Ignore))continue;
                    report.AppendLine("CLEAR "+floor.ToString("F2"));
                }
            }
            finally{File.WriteAllText(Work+"/audit.txt",report.ToString());if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);}
        }
    }
}
