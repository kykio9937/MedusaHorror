using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Experimental.Animations;

namespace MedusaHorror.Player
{
    /// <summary>
    /// Drives the player Animator combat states (sword combo / gun aim+fire) and keeps the
    /// claymore parented to the right hand. Locomotion params (Speed / grounded / Jump) stay
    /// owned by ThirdPersonController.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerAnimRig : MonoBehaviour
    {
        [Header("Refs")]
        public Animator animator;
        public GameObject swordPrefab;

        [Header("Sword socket")]
        public Vector3 swordLocalPos = Vector3.zero;
        [Tooltip("Pitch applied after the blade is aimed along the character forward axis")]
        public Vector3 swordAimEuler = new Vector3(-38f, 0f, 0f);
        public Vector3 swordLocalScale = Vector3.one;
        [Tooltip("Aim the blade along character forward instead of the hand bone axis")]
        public bool autoAlignSword = true;

        [Header("Options")]
        public bool disableLegacyPoseScripts = true;
        [Tooltip("Lift applied to the model root so the authored feet line up with the capsule bottom")]
        public float modelRootYOffset = 0.16f;

        int _attackId, _stepId, _aimId, _fireId, _emptyState;
        MeleeWeapon _melee;
        PlayerWeapon _gun;
        WeaponLoadout _loadout;
        int _lastSwing;
        int _lastShots;
        PlayerWeapon _observedGun;
        bool _aim;

        void Awake()
        {
            // Runtime NPC clones inherit the whole player prefab; only the real player (which owns a
            // ThirdPersonController) may drive weapons, HUD and combat animation.
            if (GetComponent<ThirdPersonController>() == null)
            {
                foreach (var mb in GetComponents<MonoBehaviour>())
                    if (mb is MeleeWeapon || mb is PlayerWeapon || mb is WeaponLoadout || mb is MedusaHorror.UI.WeaponHud)
                        Destroy(mb);
                enabled = false;
                return;
            }
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            _attackId = Animator.StringToHash("Attack");
            _stepId = Animator.StringToHash("ComboStep");
            _aimId = Animator.StringToHash("GunAim");
            _fireId = Animator.StringToHash("Fire");
            _emptyState = Animator.StringToHash("Empty");
        }

        void Start()
        {
            if (disableLegacyPoseScripts) DisableLegacy();
            AttachSword();
        }

        void DisableLegacy()
        {
            var body = GetComponent<MeleeSwingBody>();
            if (body != null) body.enabled = false;
            var fix = GetComponent<AphroditePoseFixer>();
            if (fix != null) fix.enabled = false;
        }

        void AttachSword()
        {
            if (swordPrefab == null || animator == null || !animator.isHuman) return;
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null) return;
            var existing = hand.Find("SwordRig");
            if (existing) { BindGrip(hand, existing); return; }
            var go = Instantiate(swordPrefab, hand);
            go.name = "SwordRig";
            go.transform.localScale = swordLocalScale;
            if (autoAlignSword)
            {
                go.transform.position = hand.position + hand.rotation * swordLocalPos;
                go.transform.rotation = Quaternion.LookRotation(transform.forward, transform.up) * Quaternion.Euler(swordAimEuler);
            }
            else
            {
                go.transform.localPosition = swordLocalPos;
                go.transform.localRotation = Quaternion.Euler(swordAimEuler);
            }
            BindGrip(hand, go.transform);
        }

        // 剑模型的 +Z 指向剑尖，+Y 沿护手。只在绑定时采样指根，挥刀时保持刚性握持。
        void BindGrip(Transform hand, Transform sword)
        {
            if (!autoAlignSword) return;
            var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (!index || !little) return;
            Vector3 across = index.position - little.position;
            Vector3 palm = (index.position + little.position) * .5f - hand.position;
            if (across.sqrMagnitude < .00001f || palm.sqrMagnitude < .00001f) return;
            Vector3 normal = Vector3.Cross(across, palm).normalized;
            if (normal.sqrMagnitude < .5f) return;
            var thumb = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            if (thumb && Vector3.Dot(normal, thumb.position - hand.position) < 0f) normal = -normal;
            Vector3 grip = hand.position + palm * .86f + normal * (palm.magnitude * .31f);
            Vector3 blade = (across.normalized + palm.normalized * .18f).normalized;
            sword.SetPositionAndRotation(grip + hand.rotation * swordLocalPos, Quaternion.LookRotation(blade, palm));
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-handsCheck") >= 0)
                Debug.Log("[SwordGrip] wristOffset=" + Vector3.Distance(hand.position, sword.position) + " axis=" + sword.localRotation);
        }

        /// <summary>Humanoid clips bake a root Y offset (Kazuko's clips sit ~1.72 m high).
        /// We never use root motion, so pin the model root every frame after animation evaluation.</summary>
        void LateUpdate()
        {

            if (animator == null) return;
            var root = animator.transform;
            if (root == null || root.parent == null) return;
            root.localPosition = new Vector3(0f, modelRootYOffset, 0f);
            root.localRotation = Quaternion.identity;
            if (trialActive) return;
            ApplySwordStance();
            ApplyBladeWeight();
        }

        void Update()
        {
            if (animator == null) return;
            Resolve();
            PollMelee();
            PollGun();
            PollFallbackInput();
            PollWeaponFallback();
            EnforceNoLegacyBody();
            TuneCombatLayer();
            TickTrial();
        }

        float _attackRequestedAt = float.NegativeInfinity;
        void TuneCombatLayer()
        {
            // The combat layer only contributes while a sword swing or the gun pose is active.
            // Keeping it at weight 1 with an empty state made the upper body drift off the
            // locomotion pose (hunched shoulders), so it is driven to 0 the rest of the time.
            if (animator.layerCount < 2) return;
            bool active = _aim || Time.time - _attackRequestedAt < 0.12f ||
                          animator.IsInTransition(1) || animator.GetCurrentAnimatorStateInfo(1).shortNameHash != _emptyState;
            float w = active ? 1f : 0f;
            float cur = animator.GetLayerWeight(1);
            float next = Mathf.MoveTowards(cur, w, Time.deltaTime * 8f);
            if (Mathf.Abs(next - cur) > 0.001f) animator.SetLayerWeight(1, next);
        }

        float _legacyTimer;
        void EnforceNoLegacyBody()
        {
            if (!disableLegacyPoseScripts) return;
            _legacyTimer += Time.unscaledDeltaTime;
            if (_legacyTimer < 1f) return;
            _legacyTimer = 0f;
            var body = GetComponent<MeleeSwingBody>();
            if (body != null && body.enabled) body.enabled = false;
        }

        Transform _swordVisual;
        public void SetSwordVisible(bool visible) { ApplySwordVisibility(!visible); }
        void ApplySwordVisibility(bool gunMode)
        {
            if (_swordVisual == null)
            {
                var all = GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "Kazuko_claymore" && all[i].childCount == 0)
                    {
                        _swordVisual = all[i];
                        break;
                    }
                }
                if (_swordVisual == null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i].name == "Kazuko_claymore") { _swordVisual = all[i]; break; }
                    }
                }
            }
            if (_swordVisual != null) _swordVisual.gameObject.SetActive(!gunMode);
        }

        void Resolve()
        {
            if (_melee == null) _melee = GetComponent<MeleeWeapon>();
            if (_gun == null) _gun = GetComponent<PlayerWeapon>();
            if (_loadout == null) _loadout = GetComponent<WeaponLoadout>();
        }

        InputReader _input;
        float _nextFallbackSwing;
        float _lastFallbackTime = -10f;
        const float ComboWindow = 0.9f;
        int _fallbackStep = -1;

        /// <summary>Fallback: if no MeleeWeapon exists on the player, drive the sword combo straight from input
        /// so the attack animations still play (damage is handled elsewhere / not at all).</summary>
        void PollFallbackInput()
        {
            if (_melee != null) return;
            if (_input == null) _input = GetComponent<InputReader>();
            if (_input == null) return;
            if (!_input.FirePressed) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (Time.time < _nextFallbackSwing) return;
            float since = Time.time - _lastFallbackTime;
            _fallbackStep = since <= ComboWindow ? (_fallbackStep + 1) % 3 : 0;
            _lastFallbackTime = Time.time;
            _nextFallbackSwing = Time.time + 0.62f;
            PlaySword(_fallbackStep);
        }

        void PollWeaponFallback()
        {
            if (_loadout != null) return;
            if (_input == null) _input = GetComponent<InputReader>();
            if (_input == null) return;
            if (!_input.Weapon2Pressed) return;   // Q 是 GameFlow 的退出键，这里只用数字键 2
            _aim = !_aim;
            animator.SetBool(_aimId, _aim);
            ApplySwordVisibility(_aim);
        }

        // 在原有全身动画上加入胸腰反向预转和重击下压。
        CharacterController _motor;
        float _stepBlend = 1f;

        // 在脚底 IK 之后使用当前脚踝作为支撑点，角色碰撞体仍由移动控制器驱动。
        void ApplySwordStance()
        {
            if (!_melee || !_melee.inputEnabled || !animator.isHuman ||
                (!_melee.IsSwinging && !_melee.IsRecovering)) return;
            if (!_motor) _motor = GetComponent<CharacterController>();
            if (!_motor || !_motor.enabled || !_motor.isGrounded) return;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var lt = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var lk = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            var lf = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rt = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var rk = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            var rf = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (!hips || !lt || !lk || !lf || !rt || !rk || !rf) return;

            float speed = Vector3.ProjectOnPlane(_motor.velocity, transform.up).magnitude;
            float still = 1f - Mathf.InverseLerp(.08f, 1.3f, speed);
            _stepBlend = Mathf.MoveTowards(_stepBlend, still, Time.deltaTime * 9f);
            float t = _melee.CutTime;
            float contact = _melee.Contact;
            bool heavy = _melee.LastComboStep == 2;
            bool left = _melee.LastComboStep == 1;
            float side = left ? -1f : 1f;
            float recover = _melee.IsRecovering ? _melee.Recovery01 : 0f;
            float ready = Mathf.SmoothStep(0f, 1f, t / (contact - .29f));
            float strike = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(contact - .32f, contact + .09f, t));
            float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .91f, recover));
            float load = ready * (1f - strike);
            float drive = strike * release;
            float step = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.07f, contact - .04f, t))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.19f, .90f, recover)));
            float scale = Mathf.Clamp(animator.humanScale, .7f, 1.4f);
            var footShift = transform.TransformDirection(new Vector3(side * .075f * step,
                (heavy ? .085f : .058f) * Mathf.Sin(Mathf.PI * step), (heavy ? .29f : .19f) * step))
                * (scale * _stepBlend);
            var lp = lf.position + (left ? footShift : Vector3.zero);
            var rp = rf.position + (left ? Vector3.zero : footShift);
            var lr = lf.rotation;
            var rr = rf.rotation;
            float weight = Mathf.Lerp(.28f, 1f, _stepBlend);
            float sink = (left ? .085f : .046f) * load + (heavy ? .145f : left ? .044f : .086f) * drive;
            hips.position += transform.TransformDirection(new Vector3(side * (.061f * drive - .048f * load),
                -sink, (heavy ? .153f : .098f) * drive - .036f * load)) * (scale * weight);
            float twist = side * ((heavy ? 6f : 10f) * load - (heavy ? 9f : 14f) * drive);
            hips.rotation = Quaternion.AngleAxis(twist * weight, transform.up) * hips.rotation;
            BendLeg(lt, lk, lf, lp, lr, -1f);
            BendLeg(rt, rk, rf, rp, rr, 1f);
        }

        void BendLeg(Transform thigh, Transform shin, Transform foot, Vector3 goal, Quaternion sole, float side)
        {
            Vector3 axis = goal - thigh.position;
            float a = Vector3.Distance(thigh.position, shin.position);
            float b = Vector3.Distance(shin.position, foot.position);
            if (axis.sqrMagnitude < .0001f || a < .001f || b < .001f) return;
            float d = Mathf.Clamp(axis.magnitude, Mathf.Abs(a - b) + .0001f, a + b - .0001f);
            axis.Normalize();
            float along = (a*a - b*b + d*d) / (2f*d);
            var pole = Vector3.ProjectOnPlane(transform.forward + transform.right * (.23f * side), axis).normalized;
            var knee = axis * along + pole * Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
            thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, knee) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, thigh.position + axis*d - shin.position) * shin.rotation;
            foot.rotation = sole;
        }

        void ApplyBladeWeight()
        {
            if(_melee==null || !animator || !animator.isHuman || !_melee.inputEnabled ||
                !(_melee.IsSwinging || _melee.IsRecovering))return;
            var chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            var spine=animator.GetBoneTransform(HumanBodyBones.Spine);
            // 保留动画片段的肩肘轨迹。小幅附加旋转随胸廓移动，避免将手拉向固定世界方向。
            var phase = _melee.SupportPhase;
            bool heavy = _melee.LastComboStep == 2;
            bool reverse = _melee.LastComboStep == 1;
            float settle = _melee.IsRecovering
                ? 1f - Mathf.SmoothStep(0f, 1f, _melee.Recovery01 / .64f) : 1f;
            float turn = _melee.Turn * settle;
            var up = transform.up;
            var right = transform.right;
            if (spine) spine.rotation = Quaternion.AngleAxis(turn * (heavy ? 1f : 2f), up) * spine.rotation;
            if (chest)
            {
                float pitch = heavy ? -4f * turn : 0f;
                chest.rotation = Quaternion.AngleAxis(pitch, right)
                    * Quaternion.AngleAxis(turn * (heavy ? 1.5f : 4f), up) * chest.rotation;
            }

            var upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var forearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            if (!upper || !forearm) return;
            float guard = (reverse ? phase.y : phase.x) * settle;
            float release = (reverse ? phase.x : phase.y) * settle;
            // 左手护胸时屈肘，刀刃通过时向后让位。腕部沿用原握姿。
            float reach = (heavy ? 12f : 8f) * guard - 10f * release;
            upper.rotation = Quaternion.AngleAxis(-reach, right)
                * Quaternion.AngleAxis(-6f * release, transform.forward) * upper.rotation;
            forearm.rotation = Quaternion.AngleAxis(-(heavy ? 15f : 10f) * guard + 4f * release, right)
                * forearm.rotation;
        }

        void PollMelee()
        {
            if (_melee == null) return;
            if (_melee.SwingCount == _lastSwing) return;
            _lastSwing = _melee.SwingCount;
            PlaySword(_melee.LastComboStep);
        }

        void PollGun()
        {
            var activeGun = _loadout != null && _loadout.Current == WeaponKind.Rifle ? _loadout.rifle : _gun;
            if (activeGun != _observedGun)
            {
                _observedGun = activeGun;
                _lastShots = activeGun != null ? activeGun.ShotsFired : 0;
            }
            if (activeGun != null && activeGun.ShotsFired != _lastShots)
            {
                _lastShots = activeGun.ShotsFired;
                animator.SetTrigger(_fireId);
            }
            bool want = _loadout != null && _loadout.Current != WeaponKind.Sword;
            if (want != _aim)
            {
                _aim = want;
                animator.SetBool(_aimId, want);
                ApplySwordVisibility(want);
            }
        }

        public bool IsAiming { get { return _aim; } }

        /// <summary>step01: 0..2 current combo step.</summary>
        PlayableGraph trialGraph;
        AnimationMixerPlayable trialMixer;
        AnimationPlayableOutput trialOutput;
        readonly AnimationClipPlayable[] cuts = new AnimationClipPlayable[6];
        [Tooltip("启用 Melee 2 全身轻击 1、2、3。默认沿用 Synty。")]
        public bool useMelee2FullBody;
        bool melee2Active;
        bool trialActive;
        bool joinedCut;
        float reconnectTime = -100f;
        float releaseAt = -1f;
        int trialStep;

        bool StartTrial(int step)
        {
            if (!animator.isHuman || step < 0 || step > 2) return false;
            if (trialGraph.IsValid() && useMelee2FullBody != melee2Active)
                trialGraph.Destroy();
            if (!trialGraph.IsValid())
            {
                var clips = new AnimationClip[6];
                melee2Active = useMelee2FullBody;
                if (melee2Active)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var clip = Resources.Load<AnimationClip>("Melee2Sword/Sword@LightAttack" + (i+1));
                        if (!clip || !clip.humanMotion) { melee2Active = false; break; }
                        clips[i*2] = clips[i*2+1] = clip;
                    }
                    if (!melee2Active) System.Array.Clear(clips, 0, clips.Length);
                }
                for (int i=0; !melee2Active && i<6; ++i)
                {
                    string key = "SwordTrial20/" + "ABC"[i/2] + (i%2==1 ? "Return" : "");
                    foreach (var c in Resources.LoadAll<AnimationClip>(key))
                        if (c.humanMotion && c.name == "A_Attack_LightCombo01" + "ABC"[i/2] +
                            (i%2==1 ? "_ReturnToIdle_Sword" : "_Sword")) { clips[i]=c; break; }
                    if (!clips[i]) { Debug.LogWarning("[SwordTrial] missing " + key); return false; }
                    Debug.Log("[SwordTrial] " + key + " " + clips[i].name + " " + clips[i].length);
                }
                trialGraph = PlayableGraph.Create(melee2Active ? "Melee2LightCombo" : "SyntyLightCombo");
                trialMixer = AnimationMixerPlayable.Create(trialGraph,6);
                for (int i=0;i<6;++i)
                {
                    cuts[i] = AnimationClipPlayable.Create(trialGraph,clips[i]);
                    cuts[i].SetSpeed(0);
                    cuts[i].SetApplyFootIK(true);
                    trialGraph.Connect(cuts[i],0,trialMixer,i);
                }
                trialOutput = AnimationPlayableOutput.Create(trialGraph,"FullBody",animator);
                trialOutput.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
                trialOutput.SetSortingOrder(900);
                trialOutput.SetSourcePlayable(trialMixer);
                trialOutput.SetWeight(0);
                trialGraph.Play();
            }
            joinedCut = step > 0 && trialStep + 1 == step && Time.time - reconnectTime < .12f;
            reconnectTime = -100f;
            releaseAt = -1f;
            trialStep=step;
            trialActive=true;
            Debug.Log("[SwordTrial] step=" + step);
            return true;
        }

        void TickTrial()
        {
            if (!trialGraph.IsValid() || !trialActive) return;
            if (_melee && _melee.inputEnabled && !_aim && _melee.Chaining && Time.time - reconnectTime < .12f
                && !_melee.IsSwinging && !_melee.IsRecovering) return;
            if (!_melee || !_melee.inputEnabled || _aim || (!_melee.IsSwinging && !_melee.IsRecovering))
            {
                trialOutput.SetWeight(0);
                trialActive=false;
                return;
            }
            int index=trialStep*2;
            float t=_melee.CutTime;
            float r=_melee.IsRecovering ? _melee.Recovery01 : 0f;
            if (melee2Active)
            {
                float hitFrame = trialStep == 0 ? 42 : trialStep == 1 ? 37 : 33;
                float frame = t < _melee.Contact ? hitFrame*t/_melee.Contact
                    : Mathf.Lerp(hitFrame, hitFrame+18, Mathf.InverseLerp(_melee.Contact,1,t));
                if (_melee.IsRecovering) frame = Mathf.Lerp(hitFrame+18, 90, r);
                for (int i = 0; i < 6; i++) trialMixer.SetInputWeight(i, i == index ? 1 : 0);
                cuts[index].SetTime(frame / 60f);
                trialOutput.SetWeight(Mathf.SmoothStep(0,1,t/.2f) * (1-Mathf.SmoothStep(0,1,r)));
                return;
            }
            // 按住时保留上一刀的末姿，下一刀从同一帧接上。松手后从收招片段开头播放。
            bool pending = _melee.Chaining && trialStep < 2 && releaseAt < 0f;
            if (pending && _melee.IsRecovering) reconnectTime = Time.time;
            if (!pending && _melee.IsRecovering && releaseAt < 0f)
            {
                releaseAt = Mathf.Min(r, .99f);
                reconnectTime = -100f;
            }
            float returning = releaseAt < 0f ? 0f : Mathf.InverseLerp(releaseAt, 1f, r);
            float back=Mathf.SmoothStep(0,1,returning/.16f);
            for(int i=0;i<6;i++)
                trialMixer.SetInputWeight(i,i==index ? 1-back : i==index+1 ? back : 0f);
            // Synty 原片的命中帧中心分别是 13、32、58，按每段起始帧换算。
            float hit = trialStep == 0 ? .5f : trialStep == 1 ? 7f/20f : 13f/22f;
            float phase = t < _melee.Contact ? t * hit / _melee.Contact
                : Mathf.Lerp(hit, 1f, Mathf.InverseLerp(_melee.Contact, 1f, t));
            cuts[index].SetTime(phase * (cuts[index].GetAnimationClip().length-.001f));
            cuts[index+1].SetTime(returning * (cuts[index+1].GetAnimationClip().length-.001f));
            float enter = joinedCut ? 1f : Mathf.SmoothStep(0,1,t/.15f);
            trialOutput.SetWeight(enter * (1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,1f,returning))));
        }

        void OnDisable()
        {
            if (trialGraph.IsValid()) trialGraph.Destroy();
            trialActive=false;
        }

        public void PlaySword(int step01)
        {
            if (_loadout != null && _loadout.IsSwitching) return;
            if (animator == null) return;
            if (_melee && StartTrial(step01)) return;
            animator.SetInteger(_stepId, Mathf.Clamp(step01, 0, 2) + 1);
            animator.SetTrigger(_attackId);
            _attackRequestedAt = Time.time;
        }
    }
}










