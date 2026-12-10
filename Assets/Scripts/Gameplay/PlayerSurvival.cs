using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.UI;
using MedusaHorror.Player;
namespace MedusaHorror.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerSurvival:MonoBehaviour
    {
        Text hud;Image healthBar,hungerBar,thirstBar;float saveTimer;bool dead;
        public static PlayerSurvival Instance=>FindObjectOfType<PlayerSurvival>();
        public float MaxHealth=>SaveSystem.Data.wanderer?85:100;
        void Start()
        {
            var canvas=new GameObject("SurvivalHUD",typeof(Canvas),typeof(CanvasScaler));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=115;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            hud=W2ChoicePanel.Label(canvas.transform,"",Vector2.zero,new Vector2(380,100),22);var rt=hud.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(0,0);rt.pivot=Vector2.zero;rt.anchoredPosition=new Vector2(28,24);hud.alignment=TextAnchor.LowerLeft;
            healthBar=Bar(canvas.transform,"生命",156,new Color(.9f,.23f,.27f));hungerBar=Bar(canvas.transform,"饱食",139,new Color(.9f,.65f,.2f));thirstBar=Bar(canvas.transform,"饮水",122,new Color(.2f,.7f,.95f));
        }
        void Update()
        {
            var d=SaveSystem.Data;d.health=Mathf.Min(d.health,MaxHealth);
            bool active=!InputReader.blocked&&(GameFlow.Instance==null||GameFlow.Instance.IsRunning)&&!SceneLoader.IsLoading;
            // 仅在玩家可操作时消耗，菜单与加载不推进饥渴。
            if(active&&!dead)
            {
                AdvanceNeeds(Time.deltaTime);
                if((saveTimer+=Time.deltaTime)>15){saveTimer=0;SaveSystem.Save();}
            }
            if(hud!=null)hud.text="生命  "+Mathf.CeilToInt(d.health)+" / "+MaxHealth+"\n饱食  "+Mathf.CeilToInt(d.hunger)+"    饮水  "+Mathf.CeilToInt(d.thirst)+(d.wanderer?"\n身份：流浪者 · 失去堡垒补给保障":"");
            if(healthBar!=null){healthBar.fillAmount=d.health/MaxHealth;hungerBar.fillAmount=d.hunger/100;thirstBar.fillAmount=d.thirst/100;}
        }
        public void AdvanceNeeds(float seconds)
        {
            if(dead||seconds<=0)return;var d=SaveSystem.Data;d.hunger=Mathf.Max(0,d.hunger-seconds*.025f);d.thirst=Mathf.Max(0,d.thirst-seconds*.04f);if(d.hunger<=0||d.thirst<=0)Damage(seconds*.35f,false);
        }
        static Image Bar(Transform parent,string label,float y,Color color)
        {
            var bg=new GameObject(label+"条",typeof(RectTransform),typeof(Image));bg.transform.SetParent(parent,false);var rt=bg.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=Vector2.zero;rt.pivot=Vector2.zero;rt.anchoredPosition=new Vector2(28,y);rt.sizeDelta=new Vector2(285,11);bg.GetComponent<Image>().color=new Color(.04f,.06f,.08f,.9f);bg.GetComponent<Image>().raycastTarget=false;
            var fill=new GameObject("Fill",typeof(RectTransform),typeof(Image));fill.transform.SetParent(rt,false);var fr=fill.GetComponent<RectTransform>();fr.anchorMin=Vector2.zero;fr.anchorMax=Vector2.one;fr.offsetMin=fr.offsetMax=Vector2.zero;var img=fill.GetComponent<Image>();img.sprite=UiAtlas.ButtonOn;img.type=Image.Type.Filled;img.fillMethod=Image.FillMethod.Horizontal;img.fillOrigin=0;img.color=color;img.raycastTarget=false;return img;
        }
        public void Damage(float amount,bool number=true)
        {
            if(dead||amount<=0)return;var d=SaveSystem.Data;float actual=Mathf.Min(d.health,amount);d.health=Mathf.Max(0,d.health-amount);if(number)CombatNumbers.Show(transform.position+Vector3.up*1.6f,actual);
            if(d.health<=0){dead=true;GameFlow.FailRun("生命耗尽","读取检查点、重新开始或返回主菜单。");}
        }
        public static bool IsSupply(string id)=>id=="supply_food"||id=="supply_water"||id=="supply_medkit";
        public static bool Use(string id)
        {
            if(!IsSupply(id)||Inventory.Count(id)<1)return false;var d=SaveSystem.Data;var instance=Instance;float cap=instance!=null?instance.MaxHealth:100;
            if(id=="supply_food"&&d.hunger>=100||id=="supply_water"&&d.thirst>=100||id=="supply_medkit"&&d.health>=cap){LootToast.Show("当前状态已满，补给保留。");return false;}
            if(!Inventory.Remove(id,1))return false;
            if(id=="supply_food")d.hunger=Mathf.Min(100,d.hunger+40);if(id=="supply_water")d.thirst=Mathf.Min(100,d.thirst+50);if(id=="supply_medkit")d.health=Mathf.Min(cap,d.health+45);SaveSystem.Save();return true;
        }
    }
}
