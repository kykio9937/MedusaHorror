using UnityEngine;
using MedusaHorror.UI;
using MedusaHorror.Core;
namespace MedusaHorror.Gameplay {
 public sealed class StationDisplay:MonoBehaviour {
    public string heading;
    public Shader textShader;
    Material ink;
    void OnDestroy(){if(ink)Destroy(ink);}
    void OnEnable(){Font.textureRebuilt+=RefreshFont;}
    void OnDisable(){Font.textureRebuilt-=RefreshFont;}
    void RefreshFont(Font f){if(ink&&f==CjkFont.Get())ink.mainTexture=f.material.mainTexture;}
    TextMesh body;
    string previous;
    TextMesh Line(float y,float size,Color color){
        var t=new GameObject("Line").AddComponent<TextMesh>();
        t.transform.SetParent(transform,false);t.transform.localPosition=new Vector3(0,y,-.031f);
        t.font=CjkFont.Get();t.fontSize=64;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
        t.color=color;t.GetComponent<MeshRenderer>().sharedMaterial=ink?ink:t.font.material;return t;
    }
    void Start(){
        if(textShader){ink=new Material(textShader);RefreshFont(CjkFont.Get());}
        Line(.22f,.037f,new Color(.42f,1,.95f)).text=heading;
        body=Line(-.17f,.026f,new Color(1,.88f,.55f));
        InvokeRepeating(nameof(Refresh),0,1);
    }
    void Refresh(){
        string message=TransitJourney.HasTicket?"已出票  /  "+SceneLoader.DisplayName(TransitJourney.Destination)+"  凭票续乘":
            "霓虹街区    异星之门    荒原堡垒\n"+(Progression.Level<20?"远行需20级  ·  返程开放":"开放售票")+"    单程 "+TransitJourney.TicketPrice+" 信用点";
        if(message!=previous){body.text=message;previous=message;}
    }
 }
}
