using UnityEngine;
using MedusaHorror.UI;
namespace MedusaHorror.Gameplay
{
    public sealed class FacilityDoor : MonoBehaviour, IInteractable
    {
        public Transform[] leaves;
        public Vector3[] travel;
        public BoxCollider barrier;
        public int clearance;
        Vector3[] rest;
        float progress;
        public bool Open {get;private set;}
        bool Locked => clearance > 0 && (!IsolationRoute.Active || IsolationRoute.Active.Access < clearance);
        public bool CanInteract => Open ? progress >= 1 : progress <= 0;
        public string Hint => Locked ? (clearance==1?"需在隔离区控制台解除封锁":"需在供电站恢复电源") : Open?"关门":clearance==1?"开启消防楼梯门":clearance==2?"开启实验室安全门":"开门";
        void Awake()
        {
            rest = new Vector3[leaves.Length];
            for(int i=0;i<rest.Length;i++) rest[i]=leaves[i].position;
        }
        Renderer status;
        MaterialPropertyBlock indicator;
        static Material housing, lens;
        int shown = -1;
        void Start()
        {
            if (!housing)
            {
                housing = new Material(Shader.Find("Standard")) {color=new Color(.07f,.09f,.11f),hideFlags=HideFlags.DontSave};
                housing.SetFloat("_Metallic",.68f);
                lens = new Material(housing) {hideFlags=HideFlags.DontSave};
                lens.EnableKeyword("_EMISSION");
            }
            var y = barrier.size.y*.5f+.105f;
            Mount("门楣",y,new Vector3(.89f,.18f,.43f),housing);
            status=Mount("通行灯",y,new Vector3(.69f,.062f,.45f),lens);
            indicator=new MaterialPropertyBlock();
            RefreshLight();
        }

        Renderer Mount(string label,float y,Vector3 size,Material mat)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=label;
            var col=part.GetComponent<Collider>();
            col.enabled=false;
            Destroy(col);
            part.transform.SetParent(transform,false);
            part.transform.localPosition=Vector3.up*y;
            part.transform.localScale=size;
            var mesh=part.GetComponent<Renderer>();
            mesh.sharedMaterial=mat;
            mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return mesh;
        }

        void RefreshLight()
        {
            int state=Locked?0:Open?2:1;
            if(state==shown)return;
            shown=state;
            var color=state==0?new Color(1,.13f,.025f):state==1?new Color(.05f,.7f,1):new Color(.08f,1,.46f);
            indicator.SetColor("_Color",color);
            indicator.SetColor("_EmissionColor",color*1.8f);
            status.SetPropertyBlock(indicator);
        }

        bool Occupied()
        {
            var hero=IsolationRoute.Active?.hero;
            if(!hero)return false;
            var p=transform.InverseTransformPoint(hero.transform.position+Vector3.up);
            return Mathf.Abs(p.z)<.8f && Mathf.Abs(p.x)<barrier.size.x*.5f+.45f && Mathf.Abs(p.y)<1.6f;
        }
        public void Interact()
        {
            if(!CanInteract)return;
            if(Locked){LootToast.Show(Hint);return;}
            if(Open && Occupied()){LootToast.Show("请先离开门口");return;}
            Open=!Open;
            if(!Open)barrier.enabled=true;
        }
        void Update()
        {
            RefreshLight();
            if(!Open && progress>0 && Occupied())Open=true;
            var next=Mathf.MoveTowards(progress,Open?1:0,Time.deltaTime*1.8f);
            if(next==progress)return;
            progress=next;
            for(int i=0;i<rest.Length;i++)leaves[i].position=rest[i]+travel[i]*Mathf.SmoothStep(0,1,progress);
            barrier.enabled=progress<1;
        }
    }
}
