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
        Canvas overlay;
        readonly RectTransform[] fills=new RectTransform[3];
        readonly Text[] values=new Text[3];
        readonly int[] last={-1,-1,-1};
        int oldCap;float saveTimer;bool dead;
        public static PlayerSurvival Instance=>FindObjectOfType<PlayerSurvival>();
        public float MaxHealth=>SaveSystem.Data.wanderer?85:100;
        void Start()
        {
            var canvas=new GameObject("SurvivalHUD",typeof(Canvas),typeof(CanvasScaler));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=115;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            overlay=canvas.GetComponent<Canvas>();
            scaler.matchWidthOrHeight=.5f;
            var panel=Box(canvas.transform,"Vitals",32,164,380,116,new Color(.025f,.032f,.04f,.83f));
            panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(1,0);
            panel.anchoredPosition=new Vector2(-32,32);
            string[] titles={"生命","饱食","饮水"};
            Color[] colors={new Color(1,.36f,.32f),new Color(1,.72f,.28f),new Color(.28f,.8f,1)};
            for(int i=0;i<3;i++)
            {
                float y=92-i*34;
                Label(panel,titles[i],14,y,54,TextAnchor.MiddleLeft);
                values[i]=Label(panel,"",264,y,102,TextAnchor.MiddleRight);
                var track=Box(panel,titles[i],76,y-6,182,12,new Color(.21f,.23f,.25f));
                var bar=Box(track,"Fill",0,0,0,0,colors[i]);
                bar.anchorMax=Vector2.one;
                fills[i]=bar;
            }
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
            overlay.enabled=active&&!dead;
            Display(0,d.health,(int)MaxHealth);
            Display(1,d.hunger,100);
            Display(2,d.thirst,100);
        }
        public void AdvanceNeeds(float seconds)
        {
            if(dead||seconds<=0||gameObject.scene.name==CampaignRoute.Trial)return;
            var d=SaveSystem.Data;
            d.hunger=Mathf.Max(0,d.hunger-seconds*.025f);
            d.thirst=Mathf.Max(0,d.thirst-seconds*.04f);
            if(d.hunger<=0||d.thirst<=0)
                ApplyDamage(seconds*.35f,false,d.thirst<=0?PlayerDeathCause.Dehydration:PlayerDeathCause.Starvation);
        }
        static RectTransform Box(Transform parent,string name,float x,float y,float w,float h,Color tint)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));
            var img=go.GetComponent<Image>();img.color=tint;img.raycastTarget=false;
            var rt=img.rectTransform;rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.zero;
            rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }
        static Text Label(RectTransform parent,string title,float x,float y,float width,TextAnchor align)
        {
            var t=W2ChoicePanel.Label(parent,title,Vector2.zero,new Vector2(width,30),20);
            t.rectTransform.anchorMin=t.rectTransform.anchorMax=Vector2.zero;
            t.rectTransform.pivot=new Vector2(0,.5f);t.rectTransform.anchoredPosition=new Vector2(x,y);
            t.alignment=align;t.raycastTarget=false;return t;
        }
        void Display(int i,float amount,int cap)
        {
            int current=Mathf.Clamp(Mathf.CeilToInt(amount),0,cap);
            if(last[i]==current && (i!=0||oldCap==cap))return;
            last[i]=current;if(i==0)oldCap=cap;
            fills[i].anchorMax=new Vector2((float)current/cap,1);
            values[i].text=current+" / "+cap;
            values[i].color=current<=cap*.2f?new Color(1,.4f,.3f):Color.white;
        }
        public void Damage(float amount,bool number=true)=>ApplyDamage(amount,number,PlayerDeathCause.Combat);
        void ApplyDamage(float amount,bool number,PlayerDeathCause cause)
        {
            if(GameFlow.Instance && GameFlow.Instance.State==RunState.Failed)return;
            if(dead||amount<=0)return;var d=SaveSystem.Data;float actual=Mathf.Min(d.health,amount);d.health=Mathf.Max(0,d.health-amount);if(number)CombatNumbers.Show(transform.position+Vector3.up*1.6f,actual);
            if(d.health<=0){dead=true;GameFlow.FailRun("你倒下了",cause==PlayerDeathCause.Dehydration?"严重脱水":cause==PlayerDeathCause.Starvation?"长期饥饿":"受到致命伤害",cause);}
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
