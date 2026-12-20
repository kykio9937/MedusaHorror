using MedusaHorror.Player;
using UnityEngine;
using Cinemachine;

namespace MedusaHorror.Gameplay
{
    // 新隔离区只保留了主相机，在这里恢复原有镜头输入、武器视角及身体显隐。
    [DefaultExecutionOrder(120)]
    public sealed class IsolationView : MonoBehaviour
    {
        ThirdPersonController hero;
        CinemachineVirtualCamera rig;
        public void Bind(ThirdPersonController player)
        {
            hero = player;
            var brain = GetComponent<CinemachineBrain>();
            if (!brain) brain = gameObject.AddComponent<CinemachineBrain>();
            brain.enabled = true;
            var go = new GameObject("Isolation Follow");
            go.SetActive(false);
            rig = go.AddComponent<CinemachineVirtualCamera>();
            rig.Follow = hero.transform;
            rig.Priority = 20;
            rig.m_Lens.FieldOfView = 65f;
            rig.m_Lens.NearClipPlane = .035f;
            var follow = rig.AddCinemachineComponent<CinemachineFramingTransposer>();
            follow.m_TrackedObjectOffset = Vector3.up * 1.5f;
            follow.m_CameraDistance = 3.1f;
            follow.m_ScreenX = .45f;
            follow.m_ScreenY = .5f;
            follow.m_XDamping = follow.m_YDamping = follow.m_ZDamping = .12f;
            var control = go.AddComponent<ThirdPersonCameraInput>();
            control.input = hero.GetComponent<InputReader>();
            control.yawSource = hero.transform;
            control.initialPitch = 8f;
            control.minPitch = -75f;
            control.maxPitch = 78f;
            go.SetActive(true);
        }

        void LateUpdate()
        {
            if (!hero || !rig || !PlayerViewMode.IsFirstPerson) return;
            var eye = hero.transform.position + Vector3.up * 1.62f;
            var rot = Quaternion.Euler(rig.transform.eulerAngles.x, hero.transform.eulerAngles.y, 0f);
            transform.SetPositionAndRotation(eye, rot);
        }
        void OnDestroy()
        {
            if (rig) Destroy(rig.gameObject);
        }
    }
}
