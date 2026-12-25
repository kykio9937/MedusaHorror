using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using MedusaHorror.Gameplay;
using MedusaHorror.Core;
using MedusaHorror.Player;
using UnityEngine.UI;
using System.Linq;
using System.Reflection;

[InitializeOnLoad]
public static class DeathCheck {
    const string key="Medusa.DeathCheck";
    static int step;
    static double since;
    static Transform head;
    static float cam;
    static Monster[] enemies;
    static int kills;
    static bool failed;
    static DeathCheck(){
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){
                SaveSystem.BeginDemo(SaveSystem.CreateNewData());
                SaveSystem.Data.captainBriefingDone=true;
                SaveSystem.Data.hospitalTrainingPassed=true;
                InputReader.debugOverrideEnabled=true;
                Next(0);
            }
            if(s==PlayModeStateChange.EnteredEditMode){
                SessionState.SetBool(key,false);
                if(Application.isBatchMode)EditorApplication.Exit(failed?1:0);
            }
        };
    }
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");
        SessionState.SetBool(key,true);EditorApplication.isPlaying=true;
    }
    static void Next(int n){step=n;since=EditorApplication.timeSinceStartup;}
    static void Require(bool b,string m){Debug.Log("CHECK "+step+" "+b+" "+m);if(!b)throw new System.Exception(m);}
    static void Tick(){
        if(!SessionState.GetBool(key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try{
            var t=EditorApplication.timeSinceStartup-since;
            if(t>80)throw new System.Exception("timeout "+step);
            if((step==10||step==11)&&head && Time.frameCount%90==0)Debug.Log("CHECK head "+head.position+" t="+t);
            if(step==20 && t>.42){
                foreach(var enemy in enemies){
                    var actor=enemy.GetComponentInChildren<Animator>();
                    Require(enemy.IsDead && !enemy.GetComponent<Collider>().enabled && actor.GetCurrentAnimatorStateInfo(0).IsName("Dead"),enemy.name+" "+actor.GetCurrentAnimatorClipInfo(0).First().clip.name);
                }
                Require(SaveSystem.Data.killCount==kills+3,"one kill per monster");
                Next(1);return;
            }
            if(t<3||SceneLoader.IsLoading)return;
            var player=Object.FindObjectOfType<ThirdPersonController>();
            if(!player)return;
            var flow=GameFlow.Ensure();
            var data=SaveSystem.Data;
            var pet=player.GetComponent<PlayerPetrify>();
            var panel=flow.GetComponentsInChildren<Text>(true).First(x=>x.name=="FlowTitle");
            if(step==0||step==2){
                InputReader.blocked=false;
                if(pet)pet.ApplyImpact(999);
                Require(PlayerRef.Transform==player.transform && (!pet||(!pet.dead&&pet.value==0)),"no petrification");
                data.level=15;data.preferThirdPerson=step==2;PlayerViewMode.ResetForScene();
                Inventory.Add("supply_food","口粮",1,"","消耗");
                if(step==0){
                    kills=data.killCount;
                    enemies=new[]{"Orc","EvilMage","Golem"}.Select(id=>{
                        var root=new GameObject(id);
                        root.SetActive(false);
                        root.transform.position=player.transform.position+Vector3.right*2;
                        Object.Instantiate(Resources.Load<GameObject>("Siege/"+id),root.transform,false);
                        root.AddComponent<CapsuleCollider>();
                        var monster=root.AddComponent<Monster>();monster.enabled=false;root.SetActive(true);
                        monster.TakeDamage(9999);monster.TakeDamage(9999);
                        return monster;
                    }).ToArray();
                    Next(20);return;
                }
                Next(step+1);return;
            }
            if(step==1||step==3){
                head=player.GetComponentsInChildren<Animator>().First(a=>a.isHuman).GetBoneTransform(HumanBodyBones.Head);
                cam=Camera.main.transform.position.y;
                if(step==1){
                    var go=new GameObject("test attacker");go.SetActive(false);
                    var m=go.AddComponent<Monster>();m.damage=100;m.respectWalls=false;
                    data.health=10;
                    typeof(Monster).GetMethod("Attack",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(m,new object[]{player.transform});
                    Object.Destroy(go);
                }else{
                    data.health=.1f;data.thirst=0;PlayerSurvival.Instance.AdvanceNeeds(2);
                }
                Require(flow.State==RunState.Failed && data.health==0 && (!pet||!pet.dead),"death "+panel.text);
                Next(step==1?10:11);return;
            }
            if(step==10||step==11){
                float clearance=player.GetComponent<PlayerDeathPresentation>().HeadClearance;
                Debug.Log("CHECK ground="+player.transform.position+" head clearance="+clearance+" rig="+player.GetComponentInChildren<PlayerAnimRig>(true)?.modelRootYOffset);
                Require(clearance<.65f && clearance>0,"head clearance "+clearance+" camera drop "+(cam-Camera.main.transform.position.y));
                Require(panel.text=="你倒下了" && panel.GetComponentInParent<CanvasGroup>().interactable,"menu active");
                if(step==10){
                    Require(cam-Camera.main.transform.position.y>.4f,"first person fall");
                    flow.GetComponentsInChildren<Button>().First(b=>b.name=="BtnPrimary").onClick.Invoke();
                    Next(12);return;
                }
                flow.Restart();Next(13);return;
            }
            if(step==12){
                Require(data.health>0 && data.droppedBackpacks.Count==1 && player.enabled,"respawn bag");
                Object.FindObjectOfType<DroppedBackpackPickup>().Interact();
                Require(data.droppedBackpacks.Count==0,"recovered");
                Next(2);return;
            }
            if(step==13){SceneManager.LoadScene(CampaignRoute.Trial);Next(14);return;}
            if(step==14){
                InputReader.blocked=false;
                pet.ApplyImpact(15);
                PlayerSurvival.Instance.Damage(999);
                Require(!pet.dead && !pet.enabled && panel.text=="你倒下了","W1 health death");
                Next(16);return;
            }
            if(step==16){flow.Restart();Next(17);return;}
            if(step==17){
                if(pet)pet.ApplyImpact(999);
                Require(pet.dead && flow.State==RunState.Failed && panel.text=="石化失控","trial stone");
                Next(15);return;
            }
            Require(panel.GetComponentInParent<CanvasGroup>().interactable,"stone menu");
            Debug.Log("CHECK PASS");
            EditorApplication.isPlaying=false;
        }catch(System.Exception e){Debug.LogError("CHECK "+e);failed=true;EditorApplication.isPlaying=false;}
    }
}
