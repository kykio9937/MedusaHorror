using UnityEngine;
namespace MedusaHorror.Gameplay {
public class IsolationConsole:MonoBehaviour,IInteractable{
 public IsolationRoute route;public int from;
 public bool CanInteract=>route&&route.Access==from&&route.Zone==from&&route.Ready(from);
 public string Hint=>from==0?"刷权限卡 · 解锁消防楼梯":"安装保险丝并输入 0713 · 恢复供电";
 public void Interact(){if(CanInteract)route.Transfer(from);}
}
}
