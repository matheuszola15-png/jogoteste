using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Configura o projeto antes de compilar (Unity Build Automation: "Pre-export method" = BuildSetup.PreExport).
// Também dá pra rodar pelo menu Bastiao > Configurar projeto, se um dia abrir no editor.
public static class BuildSetup
{
    [MenuItem("Bastiao/Configurar projeto")]
    public static void PreExport()
    {
        PlayerSettings.companyName = "MatheusZola";
        PlayerSettings.productName = "Ultimo Bastiao";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.matheuszola.ultimobastiao");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.matheuszola.ultimobastiao");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

        // Entrada: sistema novo + antigo ("Both").
        try
        {
            Object[] ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps != null && ps.Length > 0)
            {
                SerializedObject so = new SerializedObject(ps[0]);
                SerializedProperty p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue != 2) { p.intValue = 2; so.ApplyModifiedProperties(); }
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[Bastiao] Não ajustei a entrada: " + e.Message); }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[Bastiao] Projeto configurado para build.");
    }
}
