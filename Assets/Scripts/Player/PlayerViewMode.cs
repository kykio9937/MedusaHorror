using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace MedusaHorror.Player
{
    public static class PlayerViewMode
    {
        static bool _thirdPerson;
        public static bool ThirdPersonAllowed => Progression.Level >= 10;
        public static bool IsFirstPerson => !ThirdPersonAllowed || !_thirdPerson;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _thirdPerson = false; }
        public static void ResetForScene() { _thirdPerson = ThirdPersonAllowed && SaveSystem.Data.preferThirdPerson; }
        public static void RequireFirstPerson() { _thirdPerson = false; }
        public static bool Toggle(WeaponLoadout loadout)
        {
            if (InputReader.blocked || SceneLoader.IsLoading || (loadout != null && loadout.IsSwitching)) return false;
            if (!ThirdPersonAllowed)
            {
                LootToast.Show("达到 10 级后可按 T 切换视角"); return false;
            }
            _thirdPerson = !_thirdPerson; SaveSystem.Data.preferThirdPerson = _thirdPerson;

            return true;
        }
        public static bool TogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.T);
#endif
        }
    }
}
