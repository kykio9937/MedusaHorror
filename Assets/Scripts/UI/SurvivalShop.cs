using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;
namespace MedusaHorror.UI
{
    public sealed class SurvivalShop:MonoBehaviour
    {
        static SurvivalShop instance;readonly InteractionPanelInput input=new InteractionPanelInput();Text balance;
        public static void Open(){if(instance==null){instance=new GameObject("补给商店").AddComponent<SurvivalShop>();instance.Build();}}
        void Build()
        {
            input.Open();var canvas=W2ChoicePanel.Canvas(transform,"SupplyCanvas");var p=new GameObject("Panel",typeof(RectTransform),typeof(Image));p.transform.SetParent(canvas,false);var rt=p.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(720,560);
            W2ChoicePanel.Label(rt,UnityEngine.SceneManagement.SceneManager.GetActiveScene().name switch {CampaignRoute.Station=>"站台补给站","W4_NeonStreet"=>"南港便利店",_=>"荒原补给站"},new Vector2(0,210),new Vector2(620,50),32);
            balance=W2ChoicePanel.Label(rt,"",new Vector2(0,150),new Vector2(620,40));
            W2ChoicePanel.Choice(rt,"口粮 · 饱食+40 · 25信用点",new Vector2(0,65),new Vector2(620,60),()=>Buy("supply_food","口粮",25));
            W2ChoicePanel.Choice(rt,"净水 · 饮水+50 · 20信用点",new Vector2(0,-15),new Vector2(620,60),()=>Buy("supply_water","净水",20));
            W2ChoicePanel.Choice(rt,"急救包 · 生命+45 · 50信用点",new Vector2(0,-95),new Vector2(620,60),()=>Buy("supply_medkit","急救包",50));
            W2ChoicePanel.Choice(rt,"关闭",new Vector2(0,-205),new Vector2(620,60),Close);MenuTheme.Apply(rt);Refresh();
        }
        public bool Buy(string id,string label,int cost)
        {
            int price=id=="supply_food"?25:id=="supply_water"?20:id=="supply_medkit"?50:-1;
            if(price<0)return false;
            if(!Wallet.Spend(price)){Gameplay.LootToast.Show("信用点不足");return false;}
            Inventory.Add(id,id=="supply_food"?"口粮":id=="supply_water"?"净水":"急救包",1,"在背包中使用恢复状态","消耗");Refresh();return true;
        }
        void Refresh(){balance.text="持有 "+Wallet.Coins+" 信用点 · 购买后按 Tab 在背包使用";}
        void Update(){if(InteractionPanelInput.Pressed(KeyCode.Escape))Close();}
        public void Close(){input.Close();Destroy(gameObject);}
        void OnDestroy(){input.Close();if(instance==this)instance=null;}
    }
}
