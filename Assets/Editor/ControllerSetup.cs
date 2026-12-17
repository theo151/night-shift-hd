using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Adds Unity's Input System package (Xbox, DualShock 4, DualSense and other gamepads) and switches the player to
    /// "Both" input handling, so the keyboard code paths keep working next to the pads. Unity restarts once afterwards.
    /// </summary>
    public static class ControllerSetup
    {
        static AddRequest req;

        [MenuItem("Night Shift/Install controller support")]
        static void Install()
        {
            req = Client.Add("com.unity.inputsystem");
            EditorApplication.update += Wait;
            Debug.Log("[NightShift] Adding com.unity.inputsystem…");
        }

        static void Wait()
        {
            if (req == null || !req.IsCompleted) return;
            EditorApplication.update -= Wait;
            if (req.Status == StatusCode.Success) { Debug.Log("[NightShift] Input System " + req.Result.version + " added"); Both(); }
            else Debug.LogError("[NightShift] Input System install failed: " + req.Error?.message);
            req = null;
        }

        [MenuItem("Night Shift/Input handling: Both")]
        static void Both()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps == null || ps.Length == 0) return;
            var so = new SerializedObject(ps[0]); var p = so.FindProperty("activeInputHandler");
            if (p == null) { Debug.LogError("[NightShift] activeInputHandler not found"); return; }
            if (p.intValue == 2) { Debug.Log("[NightShift] Input handling already set to Both"); return; }
            p.intValue = 2; so.ApplyModifiedProperties(); AssetDatabase.SaveAssets();
            if (EditorUtility.DisplayDialog("Night Shift", "Controller support needs Unity to restart once. Restart now?", "Restart", "Later"))
                EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());
        }
    }
}
