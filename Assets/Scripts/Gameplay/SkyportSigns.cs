using UnityEngine;

namespace MedusaHorror.Gameplay
{
    // 仅站牌共享一份深度测试材质，字体图集重建时跟随更新。
    public sealed class SkyportSigns : MonoBehaviour
    {
        public Shader signShader;
        Material signs;
        Font font;
        void OnEnable()
        {
            if(!signShader)return;
            font=UI.CjkFont.Get();
            if(!font)return;
            signs=new Material(signShader);
            foreach(var t in GetComponentsInChildren<TextMesh>(true))
                if(t.font==font)t.GetComponent<Renderer>().sharedMaterial=signs;
            Refresh(font);
            Font.textureRebuilt+=Refresh;
        }
        void Refresh(Font f)
        {
            if(f==font && signs)signs.mainTexture=f.material.mainTexture;
        }
        void OnDisable()
        {
            Font.textureRebuilt-=Refresh;
            if(signs)Destroy(signs);
        }
    }
}
