using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Gameplay;
namespace MedusaHorror.UI
{
    public sealed class TrainingEntranceGuide:MonoBehaviour
    {
        Transform target;Transform player;Text label;
        void Start()
        {
            foreach(var p in FindObjectsOfType<WorldTravelPoint>())if(p.trainingHub)target=p.transform;
            if(target==null){Destroy(gameObject);return;}
            var canvas=new GameObject("TrainingGuideCanvas",typeof(Canvas),typeof(CanvasScaler));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=119;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            label=W2ChoicePanel.Label(canvas.transform,"",Vector2.zero,new Vector2(300,60),21);label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.4f,1,1);
        }
        void LateUpdate()
        {
            if(target==null||label==null||Camera.main==null)return;
            if(player==null){var controller=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();if(controller==null)return;player=controller.transform;}
            var point=Camera.main.WorldToScreenPoint(target.position+Vector3.up*3);var parent=(RectTransform)label.transform.parent;
            if(point.z<0){point.x=Screen.width-point.x;point.y=Screen.height*.75f;}
            point.x=Mathf.Clamp(point.x,180,Screen.width-180);point.y=Mathf.Clamp(point.y,100,Screen.height-90);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,point,null,out var local);label.rectTransform.anchoredPosition=local;
            label.text="训练入口 · 医院 / W0\n"+Mathf.RoundToInt(Vector3.Distance(player.position,target.position))+" 米";
            label.enabled=!MedusaHorror.Player.InputReader.blocked;
        }
    }
}
