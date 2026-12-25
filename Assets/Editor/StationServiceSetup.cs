using UnityEditor.SceneManagement;
using UnityEngine;
using MedusaHorror.EditorTools;

// 站务对象已经落在 W3 中。复验时保留关卡设计者后续调整的坐标。
public static class StationServiceSetup
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");
        foreach(var name in new[]{"StationDispatcher","StationSupplyMerchant","StationReturnGate"})
            if(!GameObject.Find(name))throw new System.Exception("W3 缺少站务对象 "+name);
        W3ExperienceValidation.Start();
    }
}
