using UnityEditor;
using UnityEditor.SceneManagement;
public class IsolationCheck {
 public static void Run(){
 EditorSceneManager.OpenScene("Assets/Scenes/W1_Hospital.unity");
 EditorApplication.EnterPlaymode();
 }
}
