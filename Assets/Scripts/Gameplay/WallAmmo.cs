using UnityEngine;
using MedusaHorror.Player;
namespace MedusaHorror.Gameplay {
 public sealed class WallAmmo:MonoBehaviour,IInteractable {
 float next;
 public bool CanInteract=>FortressSiege.Instance && (FortressSiege.Instance.Fighting||FortressSiege.Instance.Preparing) && Time.time>=next;
 public string Hint=>"防守补给 · 领取备用弹药";
 public void Interact(){
 if(!CanInteract)return;
 var p=FindObjectOfType<ThirdPersonController>();
 if(!p)return;
 var gun=p.GetComponentsInChildren<PlayerWeapon>(true);
 bool given=false;
 foreach(var w in gun)if(w.reserveAmmo<240){w.reserveAmmo=Mathf.Min(240,w.reserveAmmo+(TrailSite.Ready(0)?75:45));given=true;}
 if(given)next=Time.time+30;
 LootToast.Show(given?"弹药已补充":"备用弹药已满");
 }
 }
}
