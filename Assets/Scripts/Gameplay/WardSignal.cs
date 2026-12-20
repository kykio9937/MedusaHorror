using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.UI;
namespace MedusaHorror.Gameplay
{
    public sealed class WardSignal : MonoBehaviour
    {
        IsolationRoute route;
        AudioSource speaker;
        Light[] lamps;
        AudioClip call;
        float nextCall,alarmEnd;
        bool announced,alarm;
        int power=-1;

        public void Bind(IsolationRoute owner)
        {
            route=owner;
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            speaker.volume=.19f;
            const int rate=22050;
            var samples=new float[rate*2];
            for(int i=0;i<samples.Length;i++){
                float time=(float)i/rate;
                int beat=Mathf.Min(3,(int)(time/.32f));
                float local=time-beat*.32f;
                float length=beat==3?.61f:.145f;
                if(local<length)samples[i]=Mathf.Sin(local*2*Mathf.PI*685)*Mathf.Clamp01(local*90)*Mathf.Clamp01((length-local)*45);
            }
            call=AudioClip.Create("病房呼叫",samples.Length,1,rate,false);
            call.SetData(samples,0);
            lamps=new Light[9];
            for(int i=0;i<lamps.Length;i++){
                var lamp=new GameObject("应急照明 "+i).AddComponent<Light>();
                lamp.transform.SetParent(route.nodes[i],false);
                lamp.transform.localPosition=Vector3.up*2.05f;
                lamp.range=4.5f;
                lamp.shadows=LightShadows.None;
                lamps[i]=lamp;
            }
            nextCall=Time.time+1.5f;
        }
        void Update()
        {
            if(!route||!route.hero||CheckpointSystem.Restoring||SceneLoader.IsLoading||TrialAwakening.Playing)return;
            if(power!=route.Access){
                power=route.Access;
                if(power==2)speaker.Stop();
                for(int i=0;i<lamps.Length;i++){
                    lamps[i].color=power==2?new Color(.69f,.87f,1):new Color(1,.37f,.12f);
                    lamps[i].intensity=power==2?1.25f:.54f;
                }
            }
            if(power<2&&Time.time>=nextCall){
                speaker.PlayOneShot(call);
                nextCall=Time.time+32;
                if(!announced){
                    announced=true;
                    StoryBanner.Show("呼叫频道 07 · 三短一长","“有人听见吗？我们被困在地下。请恢复备用电源……有人听见吗？”",8);
                }
            }
            if(!alarm&&power==2&&route.Zone==2&&!ExitPortal.BossDefeated){
                alarm=true;alarmEnd=Time.time+6;
                speaker.pitch=.68f;speaker.PlayOneShot(call);
            }
            if(alarm){
                bool warning=Time.time<alarmEnd&&!ExitPortal.BossDefeated;
                for(int i=6;i<9;i++){
                    lamps[i].color=warning?new Color(1,.09f,.03f):new Color(.69f,.87f,1);
                    lamps[i].intensity=warning?1.6f+.7f*Mathf.Sin(Time.time*4):1.25f;
                }
                if(ExitPortal.BossDefeated)lamps[8].color=new Color(.09f,1,.52f);
            }
        }
        void OnDestroy(){if(call)Destroy(call);}
    }
}
