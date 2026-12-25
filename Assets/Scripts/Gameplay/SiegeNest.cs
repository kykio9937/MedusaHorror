using UnityEngine;
using UnityEngine.AI;
using MedusaHorror.Core;
using MedusaHorror.UI;

namespace MedusaHorror.Gameplay
{
    public sealed class SiegeNest : MonoBehaviour
    {
        const int GuardMask = 7;
        int deployed;
        readonly Vector3[] guardPositions = new Vector3[3];
        float retryAt;
        public bool Cleared => (SaveSystem.Data.nestDefeatedMask & GuardMask) == GuardMask;

        void Update()
        {
            if (Cleared || TrailSite.Ready(4) || SaveSystem.Data.fortressOutcome != 0) return;
            if ((deployed | SaveSystem.Data.nestDefeatedMask) == GuardMask) return;
            var player = PlayerRef.Transform;
            if (!player || (player.position - transform.position).sqrMagnitude > 70 * 70 || Time.time < retryAt)
                return;

            retryAt = Time.time + 3;
            for (int i = 0; i < 3; i++)
            {
                int bit = 1 << i;
                if (((deployed | SaveSystem.Data.nestDefeatedMask) & bit) != 0) continue;
                if (!TrySpawnPoint(i, out var position)) continue;

                var root = new GameObject(i == 2 ? "巢穴投射者" : "巢穴守卫");
                root.SetActive(false);
                root.transform.position = position;
                var model = Resources.Load<GameObject>(i == 2 ? "Siege/EvilMage" : "Siege/Orc");
                if (model) Instantiate(model, root.transform, false);
                var monster = root.AddComponent<Monster>();
                monster.displayName = root.name;
                monster.kind = i == 2 ? Monster.Kind.Spitter : Monster.Kind.Stalker;
                monster.maxHealth = 100;
                monster.respectWalls = true;
                var body = root.AddComponent<CapsuleCollider>();
                body.height = 2;
                body.center = Vector3.up;
                body.isTrigger = true;
                monster.Died += _ =>
                {
                    SaveSystem.Data.nestDefeatedMask |= bit;
                    SaveSystem.Save();
                    if (Cleared) LootToast.Show("巢穴守卫已清理，靠近核心按 F 将它关闭。");
                };
                root.SetActive(true);
                if (!monster.GetComponent<NavMeshAgent>().isOnNavMesh)
                {
                    root.SetActive(false);
                    Destroy(root);
                    continue;
                }
                guardPositions[i] = position;
                deployed |= bit;
            }
        }
        bool TrySpawnPoint(int index, out Vector3 position)
        {
            var origin = transform.position;
            position = default;
            if (!NavMesh.SamplePosition(origin, out var entrance, 9, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            for (int ring = 0; ring < 3; ring++)
            for (int offset = 0; offset < 16; offset++)
            {
                int turn = offset == 0 ? 0 : (offset % 2 == 0 ? -offset / 2 : (offset + 1) / 2);
                float angle = index * Mathf.PI * 2 / 3 + turn * Mathf.PI / 8;
                var point = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (8 + ring * 4);
                if (!NavMesh.SamplePosition(point, out var floor, 4, NavMesh.AllAreas)) continue;
                bool occupied = false;
                for (int i = 0; i < guardPositions.Length; i++)
                    if ((deployed & (1 << i)) != 0 && (guardPositions[i] - floor.position).sqrMagnitude < 9)
                        occupied = true;
                if (occupied || !NavMesh.CalculatePath(entrance.position, floor.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) continue;
                position = floor.position;
                return true;
            }
            return false;
        }
    }
}
