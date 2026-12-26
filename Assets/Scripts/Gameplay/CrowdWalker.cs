using UnityEngine;

namespace MedusaHorror.Gameplay
{
    /// <summary>街上的行人：在两点之间来回走，只做表现层，不参与战斗与交互。</summary>
    public class CrowdWalker : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 1.4f;
        public float pauseAtEnd = 0.6f;

        int _dir = 1;
        float _wait;
        Animator _anim;
        bool _hasSpeedParam, _hasMovingParam;
        static readonly int MovingHash = Animator.StringToHash("Moving");
        static readonly int SpeedHash = Animator.StringToHash("Speed");

        void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            if (_anim != null)
            {
                // 位移由脚本控制，root motion 会把 NPC 带偏
                _anim.applyRootMotion = false;
                var ps = _anim.parameters;
                foreach (var parameter in ps)
                {
                    if (parameter.nameHash == SpeedHash && parameter.type == AnimatorControllerParameterType.Float)
                        _hasSpeedParam = true;
                    if (parameter.nameHash == MovingHash && parameter.type == AnimatorControllerParameterType.Bool)
                        _hasMovingParam = true;
                }
            }
            // 关掉模型包自带的玩家脚本，避免行人也响应键鼠
            var mbs = GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < mbs.Length; i++)
            {
                var mb = mbs[i];
                if (mb == null || mb == this) continue;
                if (mb is MedusaHorror.Player.ThirdPersonController || mb is MedusaHorror.Player.InputReader)
                    mb.enabled = false;
            }
        }

        Vector3[] route;
        int next;
        public bool HasRoute => route != null && route.Length >= 2;

        void Start()
        {
            if (gameObject.scene.name != "W4_NeonStreet") return;
            var path = new UnityEngine.AI.NavMeshPath();
            if (!NeonExperience.FindFloor(pointA, out var a) ||
                !NeonExperience.FindFloor(pointB, out var b) ||
                !UnityEngine.AI.NavMesh.CalculatePath(a, b, -1, path) ||
                path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete || path.corners.Length < 2)
            {
                Debug.LogWarning("行人路线不可用 " + name);
                gameObject.SetActive(false);
                return;
            }

            route = path.corners;
            for (int i = 0; i < route.Length; i++)
                if (NeonExperience.FindFloor(route[i], out var floor)) route[i] = floor;
            transform.position = route[0];
            next = 1;
        }

        void SetWalking(bool walking)
        {
            if (!_anim) return;
            if (_hasSpeedParam) _anim.SetFloat(SpeedHash, walking ? speed : 0f);
            if (_hasMovingParam) _anim.SetBool(MovingHash, walking);
        }

        void Update()
        {
            if (_wait > 0f) { _wait -= Time.deltaTime; return; }
            Vector3 target = HasRoute ? route[next] : (_dir > 0 ? pointB : pointA);
            if (!HasRoute) target.y = transform.position.y;
            Vector3 d = target - transform.position;
            if (d.sqrMagnitude < .01f)
            {
                if (HasRoute && next > 0 && next < route.Length - 1)
                {
                    next += _dir;
                    return;
                }
                _dir = -_dir;
                if (HasRoute) next += _dir;
                _wait = pauseAtEnd;
                SetWalking(false);
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            d.y = 0;
            if (d.sqrMagnitude > .001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 6f * Time.deltaTime);
            SetWalking(true);
        }
    }
}
