using MedusaHorror.Core;
using UnityEngine;

namespace MedusaHorror.Gameplay
{
    /// <summary>已购车票与车程进度持久化；检查点停在站台，继续时凭票上车。</summary>
    public static class TransitJourney
    {
        public const int TicketPrice = 200;
        public static bool ValidDestination(string destination)=>destination=="W4_NeonStreet"||destination=="W5_AlienGate"||destination==CampaignRoute.City;
        public static bool HasTicket=>ValidDestination(SaveSystem.Data.trainDestination);
        public static string Destination=>SaveSystem.Data.trainDestination;
        public static bool CanDepart(string destination,out string reason)
        {
            reason="";
            if(!ValidDestination(destination)){reason="请选择有效目的地";return false;}
            if(destination!=CampaignRoute.City&&Progression.Level<CampaignRoute.StationLevel){reason="远行需要达到20级";return false;}
            if(destination==CampaignRoute.City)return true;
            return CampaignRoute.CanTravel(CampaignRoute.Station,destination,out reason);
        }
        public static bool Purchase(string destination,int fare)
        {
            if(HasTicket||!CanDepart(destination,out var reason))return false;
            int price=TicketPrice;
            if(!Wallet.CanAfford(price))return false;
            var data=SaveSystem.Data;
            data.trainDestination=destination;data.trainFare=price;data.trainRelayInspected=false;data.trainRelayRestored=false;
            if(!Wallet.Spend(price)){Clear();return false;}
            SaveSystem.Save();return true;
        }
        public static int Cancel()
        {
            if(!HasTicket)return 0;
            int refund=Mathf.Max(0,SaveSystem.Data.trainFare);Clear();
            if(refund>0)Wallet.Add(refund);else SaveSystem.Save();return refund;
        }
        static void Clear()
        {
            var data=SaveSystem.Data;data.trainDestination="";data.trainFare=0;data.trainRelayInspected=false;data.trainRelayRestored=false;
        }
        public static bool CompleteArrival(string scene)
        {
            if(!HasTicket||Destination!=scene)return false;
            SaveSystem.Data.lastTrainArrival=scene;SaveSystem.Data.trainTrips++;Clear();SaveSystem.Save();return true;
        }
    }
}
