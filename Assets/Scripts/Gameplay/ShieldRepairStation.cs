using System.Collections.Generic;
using UnityEngine;
using MedusaHorror.Core;

namespace MedusaHorror.Gameplay
{
    public sealed class ShieldRepairStation : MonoBehaviour, IInteractable
    {
        public int index;
        GameObject guard;
        LineRenderer shot;
        float shotUntil;

        internal void CreateGuard(Transform ammo, RuntimeAnimatorController idleController)
        {
            var prefab = Resources.Load<GameObject>("Siege/FortressGuard");
            if (!prefab) return;
            guard = Instantiate(prefab, transform);
            guard.name = "堡垒城墙巡防员";
            guard.transform.position = ammo.position - ammo.right * 1.7f - Vector3.up * .45f;
            var origin = guard.transform.position;
            var skins = guard.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (skins.Length > 0)
            {
                var bounds = skins[0].bounds;
                foreach (var skin in skins) bounds.Encapsulate(skin.bounds);
                if (bounds.size.y > .05f) guard.transform.localScale *= 1.82f / bounds.size.y;
                float lowest = float.PositiveInfinity;
                foreach (var skin in skins) lowest = Mathf.Min(lowest, skin.bounds.min.y);
                guard.transform.position += Vector3.up * (origin.y - lowest);
            }
            var animator = guard.GetComponentInChildren<Animator>();
            if (animator && idleController)
            {
                animator.runtimeAnimatorController = idleController;
                animator.applyRootMotion = false;
            }
            foreach (var collider in guard.GetComponentsInChildren<Collider>()) collider.enabled = false;
            guard.SetActive(false);
            shot = guard.AddComponent<LineRenderer>();
            shot.positionCount = 2;
            shot.startWidth = .045f;
            shot.endWidth = .016f;
            shot.startColor = shot.endColor = new Color(.3f, .85f, 1);
            shot.sharedMaterial = SiegeEnemy.BoltMaterial;
            shot.enabled = false;
        }

        internal void ShowGuard(bool visible)
        {
            if (guard && guard.activeSelf != visible) guard.SetActive(visible);
        }

        void Update()
        {
            if (shot && shot.enabled && Time.time >= shotUntil) shot.enabled = false;
        }
        public string Hint => (SaveSystem.Data.shieldRepairMask & (1 << index)) != 0
            ? "护罩节点 · 已使用" : "护罩节点 · 维修（3 金属零件）";
        public bool CanInteract => FortressSiege.Instance && FortressSiege.Instance.Fighting;
        public void Interact() => FortressSiege.Instance?.RepairShield(index);

        public void Support(List<Monster> enemies)
        {
            if (!CanInteract || !guard || !guard.activeInHierarchy) return;
            var origin = guard.transform.position + Vector3.up * 1.6f;
            Monster nearest = null;
            Vector3 aim = default;
            float distance = 200 * 200;
            foreach (var enemy in enemies)
            {
                if (!enemy || enemy.IsDead) continue;
                var point = enemy.transform.position + Vector3.up * 1.2f;
                float range = (point - origin).sqrMagnitude;
                if (range >= distance || Physics.Linecast(origin, point, ~0, QueryTriggerInteraction.Ignore)) continue;
                nearest = enemy;
                aim = point;
                distance = range;
            }
            if (!nearest) return;
            var heading = Vector3.ProjectOnPlane(aim - origin, Vector3.up);
            if (heading.sqrMagnitude > .01f) guard.transform.rotation = Quaternion.LookRotation(heading);
            shot.SetPosition(0, origin);
            shot.SetPosition(1, aim);
            shot.enabled = true;
            shotUntil = Time.time + .18f;
            nearest.TakeDamage(9);
        }
    }
}
