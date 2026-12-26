using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace MedusaHorror.Player
{
    /// <summary>复用双臂蒙皮，自制关键帧驱动握点，定长双骨IK负责肩肘与手腕配合。</summary>
    [DefaultExecutionOrder(180)]
    public class FirstPersonArms:MonoBehaviour
    {
        GameObject _root;
        Quaternion upperRRest, lowerRRest, upperLRest, lowerLRest;
        bool capturedRest;
        float gait, stride;
        CharacterController controller;
        Transform _upperR,_lowerR,_handR,_upperL,_lowerL,_handL;
        MeleeWeapon _melee;WeaponLoadout _loadout;Camera _camera;
        readonly List<Mesh> _meshes=new List<Mesh>();
        readonly List<Material> _materials=new List<Material>();
        Quaternion _rightRotation,_leftRotation;
        FirstPersonMotion _motion;
        float _upperLengthR, _lowerLengthR, _upperLengthL, _lowerLengthL;
        public bool Ready=>_handR!=null && _motion!=null && _motion.Ready;
        public Transform RightHand=>_handR;
        public Transform LeftHand=>_handL;
        public Transform SwordGrip=>_motion!=null?_motion.Right:null;
        public string CurrentClip=>_motion!=null?_motion.CurrentClip:null;
        public float MaxArmLengthError { get; private set; }
        void Start(){_melee=GetComponent<MeleeWeapon>();_loadout=GetComponent<WeaponLoadout>();}
        void LateUpdate()
        {
            if(_camera==null)_camera=Camera.main;if(_camera==null||_melee==null||_loadout==null)return;
            if(_root==null)Build();if(!Ready)return;
            bool visible=PlayerViewMode.IsFirstPerson&&!InputReader.blocked&&(MedusaHorror.Core.GameFlow.Instance==null||MedusaHorror.Core.GameFlow.Instance.State==MedusaHorror.Core.RunState.Running);
            _root.SetActive(visible);if(!visible){tracking=false;lag=velocity=Vector2.zero;return;}
            if(!capturedRest)
            {
                upperRRest=_upperR.localRotation; lowerRRest=_lowerR.localRotation;
                upperLRest=_upperL.localRotation; lowerLRest=_lowerL.localRotation;
                controller=GetComponent<CharacterController>();
                capturedRest=true;
            }
            // 每帧从同一参考姿态求解，避免重复转动带来的前臂扭转累积。
            _upperR.localRotation=upperRRest; _lowerR.localRotation=lowerRRest;
            _upperL.localRotation=upperLRest; _lowerL.localRotation=lowerLRest;
            FollowLook();
            release=0;
            _motion.Evaluate(_camera,Time.deltaTime);
            _root.transform.SetPositionAndRotation(_camera.transform.position,_camera.transform.rotation);
            float stow=_loadout.IsSwitching?_loadout.StowAmount:0;
            Vector3 right=_motion.Right.position,left=_motion.Left.position;
            Quaternion rotation=_motion.Right.rotation;
            Quaternion support=_motion.Left.rotation;
            if(_loadout.Current!=WeaponKind.Sword)
            {
                bool rifle=_loadout.Current==WeaponKind.Rifle;
                var gun=rifle?_loadout.rifle:_loadout.gun;
                if(gun!=null && gun.GripTarget!=null)
                {
                    var grip=gun.GripTarget;
                    float speed=controller!=null && controller.isGrounded?Vector3.ProjectOnPlane(controller.velocity,Vector3.up).magnitude:0;
                    stride=Mathf.Lerp(stride,Mathf.Clamp01(speed/4f),1-Mathf.Exp(-10*Time.deltaTime));
                    gait+=Time.deltaTime*Mathf.Lerp(5,9,stride);
                    float weight=stride*(1-gun.AimFraction*.9f)*(1-stow);
                    var sway=new Vector3(.011f*Mathf.Sin(gait),.007f*Mathf.Sin(2*gait),0)*weight;
                    sway+=new Vector3(.014f*lag.x,.012f*lag.y+.003f*Mathf.Sin(breathClock),0)*(1-gun.AimFraction)*(1-stow);
                    grip.position+=_camera.transform.TransformVector(_motion.Right.localPosition-new Vector3(.17f,-.31f,.25f)+sway);
                    grip.rotation*=_motion.Right.localRotation;
                    rotation=grip.rotation;
                    right=grip.TransformPoint(new Vector3(.028f,-.046f,-.067f));
                    left=grip.TransformPoint(rifle?new Vector3(-.023f,-.042f,.10f):new Vector3(-.046f,-.062f,-.052f));
                    support=rotation*Quaternion.Euler(rifle?-22:-8,rifle?12:20,rifle?48:14);
                    float reload=gun.ReloadGesture;
                    release=reload;
                    left+=grip.TransformVector(new Vector3(-.075f,-.16f,-.06f))*reload;
                    support*=Quaternion.Euler(22*reload,-18*reload,15*reload);
                }
            }
            else
            {
                // 以握柄为中心转动，腕关节在掌心后方。
                right+=_camera.transform.TransformVector(new Vector3(-.025f,.045f,.045f))*(1-stow);
                // 非持械手在胸前放松，挥砍时抬起平衡身体，回收时缓慢放下。
                float dt=Time.deltaTime;
                float breath=Mathf.Sin(breathClock);
                float phase=Mathf.Clamp01((Time.time-_melee.LastSwingTime)/Mathf.Max(.01f,_melee.ActiveSwingDuration));
                float wind=_melee.IsSwinging?Mathf.Sin(phase*Mathf.PI):0;
                float follow=_melee.IsRecovering?1-Mathf.SmoothStep(0,1,_melee.Recovery01):0;
                float drive=_melee.IsSwinging?.52f+.48f*wind:follow*.52f;
                guardBlend=Mathf.Lerp(guardBlend,drive,1-Mathf.Exp(-(drive>guardBlend?18:7)*dt));
                float side=_melee.LastComboStep==1?1:-1;
                float wave=Mathf.Sin(stepClock-.45f)*walkWeight;
                float rest=(1-stow)*(1-guardBlend);
                var offset=new Vector3(.013f*lag.x+.004f*Mathf.Cos(breathClock),.012f*lag.y+.006f*breath,.005f*breath);
                right+=_camera.transform.TransformVector(offset*rest);
                BladeArc(ref right,ref rotation);
                lastHand=_camera.transform.InverseTransformPoint(right);
                lastRotation=Quaternion.Inverse(_camera.transform.rotation)*rotation;
                rotation*=Quaternion.Euler(2*breath+3*lag.y,3*lag.x,2*wave+2*Mathf.Cos(breathClock)) ;
                _motion.Right.rotation=rotation;
                var guard=new Vector3(-.216f+.019f*wave+.011f*lag.x,-.22f+.009f*breath+.013f*wave+.012f*lag.y,.354f+.025f*wave);
                var supportPhase=_melee.SupportPhase*(1-stow);
                bool reverse=_melee.LastComboStep==1;
                bool heavy=_melee.LastComboStep==2;
                var brace=heavy?new Vector3(.098f,.177f,.086f):reverse?new Vector3(-.048f,.057f,.022f):new Vector3(.076f,.123f,.097f);
                var counter=heavy?new Vector3(-.076f,.04f,.018f):reverse?new Vector3(.042f,.142f,.117f):new Vector3(-.086f,.066f,.005f);
                guard+=brace*supportPhase.x+counter*supportPhase.y;
                guard+=new Vector3(.013f,-.013f,.022f)*Mathf.Sin(follow*Mathf.PI);
                left=_camera.transform.TransformPoint(guard-Vector3.up*(stow*.35f));
                support=_camera.transform.rotation*Quaternion.Euler(
                    -11+wave*5-24*supportPhase.x+(reverse?-18:9)*supportPhase.y,
                    26+side*supportPhase.x*17-side*supportPhase.y*16,
                    -18+breath*4+wave*6-22*supportPhase.x+18*supportPhase.y);
            }
            PoseGrip();
            Solve(_upperR,_lowerR,_handR,_upperLengthR,_lowerLengthR,new Vector3(.22f,-.30f-stow*.30f,.08f),new Vector3(.43f,-.55f,.04f),right,rotation*_rightRotation);
            Solve(_upperL,_lowerL,_handL,_upperLengthL,_lowerLengthL,new Vector3(-.22f,-.30f-stow*.30f,.08f),new Vector3(-.43f,-.55f,.04f),left,support*_leftRotation);
            MaxArmLengthError=Mathf.Max(Mathf.Abs(Vector3.Distance(_upperR.position,_lowerR.position)-_upperLengthR),Mathf.Abs(Vector3.Distance(_lowerR.position,_handR.position)-_lowerLengthR),Mathf.Abs(Vector3.Distance(_upperL.position,_lowerL.position)-_upperLengthL),Mathf.Abs(Vector3.Distance(_lowerL.position,_handL.position)-_lowerLengthL));
        }
        [Tooltip("使用 Omar 采样的 Melee 2 前两刀。关闭后使用原轨迹。")]
        public bool useMelee2Sword = true;
        [System.Serializable] struct GripSample { public Vector3 wrist, blade; }
        [System.Serializable] class GripTrack { public GripSample[] frames = null; }
        readonly GripTrack[] tracks = new GripTrack[2];

        void LoadGripTracks()
        {
            for (int i = 0; i < tracks.Length; i++)
            {
                var asset = Resources.Load<TextAsset>("Melee2Sword/SwordFPS@Attack" + (2-i));
                var track = asset ? JsonUtility.FromJson<GripTrack>(asset.text) : null;
                if (track?.frames?.Length == 51) tracks[i] = track;
            }
        }

        // 60 Hz 采样。按剑尖最前伸帧分段变速，沿用武器的顿帧与伤害时钟。
        void SampleCut(int step, float t, float contact, out Vector3 hand, out Quaternion blade)
        {
            var frames = tracks[step].frames;
            float hit = step == 0 ? 21 : 24;
            float frame = t < contact ? hit*t/contact
                : Mathf.Lerp(hit, 50, Mathf.InverseLerp(contact, 1, t));
            int i = Mathf.Min((int)frame, 49);
            var p = Vector3.Lerp(frames[i].wrist, frames[i+1].wrist, frame-i);
            var d = Vector3.Slerp(frames[i].blade, frames[i+1].blade, frame-i);
            // 原片横扫末端超出镜头，缩小横向幅度并给近裁面留余量。
            p.x *= .70f;
            p.z = .18f + .68f*p.z;
            p.y = .80f*p.y - .045f;
            float blend = Mathf.SmoothStep(0, 1, t/.27f);
            hand = Vector3.Lerp(origin, p, blend);
            blade = Quaternion.Slerp(initialRot, Quaternion.FromToRotation(Vector3.up, d), blend);
        }

        int swingId=-1;
        Vector3 origin;
        Quaternion initialRot;
        float carry;
        void BladeArc(ref Vector3 position,ref Quaternion rotation)
        {
            var cam=_camera.transform;
            var local=cam.InverseTransformPoint(position);
            var localRot=Quaternion.Inverse(cam.rotation)*rotation;
            if(!_melee.IsSwinging && !_melee.IsRecovering || _loadout.IsSwitching)
            {
                origin=local; initialRot=localRot; carry=0;
                return;
            }
            if(swingId!=_melee.SwingCount)
            {
                swingId=_melee.SwingCount;
                origin=lastHand.sqrMagnitude>.001f?lastHand:local;
                initialRot=lastHand.sqrMagnitude>.001f?lastRotation:localRot;
                carry=0;
            }
            int step=_melee.LastComboStep;
            bool heavy=step==2, reverse=step==1;
            float t=_melee.CutTime;
            float contact=_melee.Contact;
            float wind=contact-.24f;
            Vector3 start=heavy?new Vector3(.135f,.185f,.315f):reverse?new Vector3(-.225f,-.185f,.35f):new Vector3(.285f,.052f,.32f);
            Vector3 finish=heavy?new Vector3(.052f,-.23f,.45f):reverse?new Vector3(.25f,.086f,.395f):new Vector3(-.21f,-.19f,.395f);
            Quaternion high=Quaternion.Euler(21,0,-51);
            Quaternion low=Quaternion.Euler(102,0,65);
            Quaternion prep=heavy?Quaternion.Euler(-18,0,-11):reverse?low:high;
            Quaternion end=heavy?Quaternion.Euler(122,0,6):reverse?high:low;
            float load=Mathf.SmoothStep(0,1,t/wind);
            float cut=Mathf.SmoothStep(0,1,Mathf.InverseLerp(wind,contact+.24f,t));
            float reach=Mathf.Sin(cut*Mathf.PI);
            var hand=Vector3.Lerp(Vector3.Lerp(origin,start,load),finish,cut);
            hand+=new Vector3(heavy?.045f:.012f,heavy?-.068f:-.038f,heavy?.159f:.132f)*reach;
            var windRot=Quaternion.Slerp(initialRot,prep,load);
            var through=Quaternion.Euler(heavy?74:65,0,reverse?10:-10);
            float wrist=Mathf.SmoothStep(0,1,Mathf.InverseLerp(wind+.045f,contact+.25f,t));
            var blade=Quaternion.Slerp(Quaternion.Slerp(windRot,through,wrist),Quaternion.Slerp(through,end,wrist),wrist);
            if (useMelee2Sword && step >= 0 && step < tracks.Length && tracks[step] != null)
            {
                SampleCut(step, t, contact, out hand, out blade);
                finish = hand;
                end = blade;
            }
            if(_melee.IsRecovering)
            {
                // 松手后使用阻尼收回，收招后半段逐步交还实时待机与步态。
                float r=_melee.Recovery01;
                carry=Mathf.Lerp(carry,_melee.Chaining?1:0,1-Mathf.Exp(-16*Time.deltaTime));
                float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1,r));
                float advance=carry*settle;
                Vector3 next=reverse?new Vector3(.16f,.08f,.35f):new Vector3(-.172f,-.155f,.37f);
                Quaternion nextRot=reverse?Quaternion.Euler(1,0,-27):Quaternion.Euler(89,0,51);
                float arc=Mathf.Sin(r*Mathf.PI);
                hand=Vector3.Lerp(finish,local,settle);
                hand=Vector3.Lerp(hand,next,advance);
                hand+=new Vector3(heavy?.035f:0,-.026f,-.052f)*arc*arc;
                blade=Quaternion.Slerp(Quaternion.Slerp(end,localRot,settle),nextRot,advance);
            }
            position=cam.TransformPoint(hand);
            rotation=cam.rotation*blade;
        }
        Vector3 lastHand;
        Quaternion lastRotation;
        void Solve(Transform upper,Transform lower,Transform hand,float a,float b,Vector3 shoulder,Vector3 pole,Vector3 target,Quaternion rotation)
        {
            // 两骨解析IK只旋转骨骼，保留原有臂长；肘部由外下方的pole约束。
            Vector3 start=_camera.transform.TransformPoint(shoulder);
            // 小幅肩胛前伸补偿跨身挥砍，禁止通过拉长前臂追逐不可达目标。
            Vector3 reach=target-start;float extension=Mathf.Clamp(reach.magnitude-(a+b-.01f),0,.16f);
            start+=reach.normalized*extension;upper.position=start;
            Vector3 delta=target-start;
            float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);
            Vector3 axis=delta.sqrMagnitude>.000001f?delta.normalized:_camera.transform.forward;
            Vector3 bend=Vector3.ProjectOnPlane(_camera.transform.TransformPoint(pole)-start,axis).normalized;
            if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(-_camera.transform.up,axis).normalized;
            float along=(a*a-b*b+distance*distance)/(2*distance);
            Vector3 elbow=start+axis*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 end=start+axis*distance;
            upper.rotation=Quaternion.FromToRotation(lower.position-start,elbow-start)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,end-lower.position)*lower.rotation;
            hand.rotation=rotation;
        }
        Transform Bone(Animator animator,HumanBodyBones bone,Dictionary<Transform,Transform> map)
        {var t=animator.GetBoneTransform(bone);return t!=null&&map.ContainsKey(t)?map[t]:null;}
        void Build()
        {
            var animator=GetComponentInChildren<Animator>();if(animator==null||!animator.isHuman)return;
            _root=new GameObject("FirstPersonArms");_root.transform.SetParent(transform,false);
            var map=new Dictionary<Transform,Transform>();Clone(animator.transform,_root.transform,map);
            _upperR=Bone(animator,HumanBodyBones.RightUpperArm,map);_lowerR=Bone(animator,HumanBodyBones.RightLowerArm,map);_handR=Bone(animator,HumanBodyBones.RightHand,map);
            _upperL=Bone(animator,HumanBodyBones.LeftUpperArm,map);_lowerL=Bone(animator,HumanBodyBones.LeftLowerArm,map);_handL=Bone(animator,HumanBodyBones.LeftHand,map);
            if(_handR==null||_handL==null||_upperR==null||_upperL==null||_lowerR==null||_lowerL==null)return;
            _upperLengthR=Vector3.Distance(_upperR.position,_lowerR.position);_lowerLengthR=Vector3.Distance(_lowerR.position,_handR.position);
            _upperLengthL=Vector3.Distance(_upperL.position,_lowerL.position);_lowerLengthL=Vector3.Distance(_lowerL.position,_handL.position);
            _rightRotation=GripFrame(animator,map,true);
            _leftRotation=GripFrame(animator,map,false);
            CacheGrip(animator,map,true);
            CacheGrip(animator,map,false);
            LoadGripTracks();
            _motion=new FirstPersonMotion(transform,_melee,_loadout);
            var armBones=new HashSet<Transform>();
            foreach(var root in new[]{animator.GetBoneTransform(HumanBodyBones.RightUpperArm),animator.GetBoneTransform(HumanBodyBones.LeftUpperArm)})
                if(root!=null)foreach(var b in root.GetComponentsInChildren<Transform>())armBones.Add(b);
            foreach(var source in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                string name=source.name.ToLowerInvariant();
                if(name.Contains("claymore")||name.Contains("sword")||name.Contains("weapon")||name.Contains("hair"))continue;
                var original=source.sharedMesh;if(original==null||original.boneWeights.Length==0)continue;
                var visibleBones=armBones;
                if(name.Contains("armor"))
                {
                    // 仅显示前臂护甲，肩甲尖刺不进入第一人称镜头。
                    visibleBones=new HashSet<Transform>();
                    foreach(var elbow in new[]{animator.GetBoneTransform(HumanBodyBones.RightLowerArm),animator.GetBoneTransform(HumanBodyBones.LeftLowerArm)})
                        if(elbow!=null)foreach(var b in elbow.GetComponentsInChildren<Transform>())visibleBones.Add(b);
                }
                var weights=original.boneWeights;var allowed=new bool[weights.Length];
                for(int i=0;i<weights.Length;i++)
                {
                    var w=weights[i];
                    w.weight0=Weight(w.boneIndex0,w.weight0);w.weight1=Weight(w.boneIndex1,w.weight1);
                    w.weight2=Weight(w.boneIndex2,w.weight2);w.weight3=Weight(w.boneIndex3,w.weight3);
                    float total=w.weight0+w.weight1+w.weight2+w.weight3;allowed[i]=total>0.7f;
                    // 独立双臂不能残留胸背骨骼权重，否则肩部移动后会拉出长条蒙皮。
                    if(allowed[i]){w.weight0/=total;w.weight1/=total;w.weight2/=total;w.weight3/=total;weights[i]=w;}
                }
                var mesh=Instantiate(original);mesh.boneWeights=weights;bool any=false;
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    var indices=original.GetTriangles(sub);var kept=new List<int>();
                    for(int i=0;i<indices.Length;i+=3)if(allowed[indices[i]]&&allowed[indices[i+1]]&&allowed[indices[i+2]]){kept.Add(indices[i]);kept.Add(indices[i+1]);kept.Add(indices[i+2]);}
                    mesh.SetTriangles(kept,sub);any|=kept.Count>0;
                }
                if(!any){Destroy(mesh);continue;}
                _meshes.Add(mesh);var go=new GameObject("ArmsMesh",typeof(SkinnedMeshRenderer));go.transform.SetParent(map[source.transform],false);
                var renderer=go.GetComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;
                if(mesh.isReadable)
                {
                    var verts=mesh.vertices;

                    var srcBones=source.bones;
                    // 手套在手掌、指节外侧留出少量厚度，腕部平滑衔接袖口。
                    var glove=new bool[srcBones.Length];
                    var rh=animator.GetBoneTransform(HumanBodyBones.RightHand);
                    var lh=animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    for(int k=0;k<srcBones.Length;k++)
                        glove[k]=srcBones[k] && (srcBones[k].IsChildOf(rh)||srcBones[k].IsChildOf(lh));
                    var normals=mesh.normals;
                    if(normals.Length==verts.Length)
                    {
                        for(int v=0;v<verts.Length;v++)
                        {
                            if(!allowed[v])continue;
                            var bw=weights[v];
                            float thick=(glove[bw.boneIndex0]?bw.weight0:0)+(glove[bw.boneIndex1]?bw.weight1:0)+(glove[bw.boneIndex2]?bw.weight2:0)+(glove[bw.boneIndex3]?bw.weight3:0);
                            float scale=source.transform.TransformVector(normals[v]).magnitude;
                            if(scale>.00001f)verts[v]+=normals[v]*(.0016f*thick/scale);
                        }
                        mesh.vertices=verts;mesh.RecalculateBounds();
                    }
                }
                var materials=new Material[source.sharedMaterials.Length];
                for(int i=0;i<materials.Length;i++)
                {
                    var originalMaterial=source.sharedMaterials[i];var material=new Material(Shader.Find("Standard"));
                    // 独立前景材质。保留原网格纹理细节，降低日光下的高光。
                    if(originalMaterial!=null)material.mainTexture=originalMaterial.mainTexture;
                    material.color=name.Contains("armor")?new Color(.20f,.23f,.245f):new Color(.26f,.285f,.30f);
                    material.SetFloat("_Metallic",0);
                    material.SetFloat("_Glossiness",.08f);
                    material.SetFloat("_SpecularHighlights",0);
                    material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    materials[i]=material;_materials.Add(material);
                }
                renderer.sharedMaterials=materials;
                var bones=new Transform[source.bones.Length];for(int i=0;i<bones.Length;i++)if(source.bones[i]!=null)map.TryGetValue(source.bones[i],out bones[i]);
                renderer.bones=bones;if(source.rootBone!=null)renderer.rootBone=map[source.rootBone];renderer.updateWhenOffscreen=true;renderer.shadowCastingMode=ShadowCastingMode.Off;
                float Weight(int index,float weight)=>index>=0&&index<source.bones.Length&&visibleBones.Contains(source.bones[index])?weight:0;
            }
        }
        struct Digit
        {
            public Transform bone;
            public bool support;
            public float relaxed;
            public Quaternion rest,closed,trigger;
        }
        readonly List<Digit> digits=new List<Digit>(30);
        float triggerBlend,guardBlend;
        Vector2 lag,velocity;
        Quaternion lastLook;
        bool tracking;
        float stepClock,walkWeight,breathClock,release;
        void FollowLook()
        {
            float dt=Mathf.Min(.05f,Time.deltaTime);
            var look=_camera.transform.rotation;
            var e=(Quaternion.Inverse(lastLook)*look).eulerAngles;
            Vector2 turn=tracking && dt>.0001f ? new Vector2(-Mathf.DeltaAngle(0,e.y),Mathf.DeltaAngle(0,e.x))/dt : Vector2.zero;
            lag=Vector2.SmoothDamp(lag,Vector2.ClampMagnitude(turn/180f,1),ref velocity,.09f,20,dt);
            lastLook=look; tracking=true;
            breathClock+=dt*1.85f;
            float speed=controller!=null && controller.isGrounded?Vector3.ProjectOnPlane(controller.velocity,Vector3.up).magnitude:0;
            walkWeight=Mathf.Lerp(walkWeight,Mathf.Clamp01(speed/3),1-Mathf.Exp(-9*dt));
            stepClock+=dt*Mathf.Clamp(speed*2.3f,3,12);
        }
        void CacheGrip(Animator animator,Dictionary<Transform,Transform> map,bool right)
        {
            var palm=right?_handR:_handL;
            var index=Bone(animator,right?HumanBodyBones.RightIndexProximal:HumanBodyBones.LeftIndexProximal,map);
            var little=Bone(animator,right?HumanBodyBones.RightLittleProximal:HumanBodyBones.LeftLittleProximal,map);
            var middle=Bone(animator,right?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal,map);
            if(!index||!middle||!little)return;
            Vector3 forward=(middle.position-palm.position).normalized;
            Vector3 across=(index.position-little.position).normalized;
            Vector3 inward=Vector3.Cross(forward,across).normalized*(right?1:-1);
            Vector3 hinge=Vector3.Cross(forward,inward).normalized;
            foreach(string finger in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                int joint=0;
                foreach(string part in new[]{"Proximal","Intermediate","Distal"})
                {
                    int j=joint++;
                    if(!System.Enum.TryParse<HumanBodyBones>((right?"Right":"Left")+finger+part,out var id))continue;
                    var bone=Bone(animator,id,map);
                    if(!bone)continue;
                    var axis=bone.parent.InverseTransformDirection(hinge);
                    float bend=j==0?69:j==1?86:48;
                    if(finger=="Little" || finger=="Ring")bend+=4;
                    if(finger=="Thumb")
                    {
                        // 拇指朝食指第二指节对握，独立于其余四指的屈伸轴。
                        var tip=bone.childCount>0?bone.GetChild(0).position-bone.position:bone.position-bone.parent.position;
                        var towards=index.position+inward*.037f-across*.019f-bone.position;
                        axis=bone.parent.InverseTransformDirection(Vector3.Cross(tip,towards).normalized);
                        bend=j==0?39:j==1?34:24;
                    }
                    var closed=Quaternion.AngleAxis(bend,axis)*bone.localRotation;
                    var trigger=right&&finger=="Index"?Quaternion.AngleAxis(j==0?26:j==1?43:21,axis)*bone.localRotation:closed;
                    digits.Add(new Digit{bone=bone,support=!right,relaxed=finger=="Index"?.35f:finger=="Middle"?.46f:finger=="Ring"?.56f:finger=="Little"?.63f:.6f,rest=bone.localRotation,closed=closed,trigger=trigger});
                }
            }
        }
        void PoseGrip()
        {
            float target=_loadout.Current==WeaponKind.Sword?0:1;
            triggerBlend=Mathf.MoveTowards(triggerBlend,target,Time.deltaTime*9);
            foreach(var digit in digits)
                {
                float tension=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f-digit.relaxed*.28f,1.04f-digit.relaxed*.24f,guardBlend));
                float open=.62f*digit.relaxed+.05f*Mathf.Sin(breathClock+digit.relaxed*5);
                float curl=digit.support?Mathf.Lerp(open,.95f,Mathf.Max(triggerBlend*(1-.78f*release),tension)):1;
                digit.bone.localRotation=Quaternion.Slerp(digit.rest,Quaternion.Slerp(digit.closed,digit.trigger,triggerBlend),curl);
            }
        }
        Quaternion GripFrame(Animator animator,Dictionary<Transform,Transform> map,bool right)
        {
            var hand=right?_handR:_handL;
            var middle=Bone(animator,right?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal,map);
            var index=Bone(animator,right?HumanBodyBones.RightIndexProximal:HumanBodyBones.LeftIndexProximal,map);
            var little=Bone(animator,right?HumanBodyBones.RightLittleProximal:HumanBodyBones.LeftLittleProximal,map);
            Vector3 forward=(middle.position-hand.position).normalized;
            Vector3 normal=Vector3.Cross(forward,index.position-little.position).normalized*(right?1:-1);
            Quaternion localFrame=Quaternion.Inverse(hand.rotation)*Quaternion.LookRotation(forward,normal);
            return Quaternion.LookRotation(Vector3.forward,right?Vector3.left:Vector3.right)*Quaternion.Inverse(localFrame);
        }
        static void Clone(Transform source,Transform parent,Dictionary<Transform,Transform> map)
        {
            var t=new GameObject(source.name).transform;t.SetParent(parent,false);t.localPosition=source.localPosition;t.localRotation=source.localRotation;t.localScale=source.localScale;map[source]=t;
            foreach(Transform child in source)Clone(child,t,map);
        }
        void OnDestroy(){_motion?.Dispose();if(_root!=null)Destroy(_root);foreach(var mesh in _meshes)if(mesh!=null)Destroy(mesh);foreach(var material in _materials)if(material!=null)Destroy(material);}
    }
}
