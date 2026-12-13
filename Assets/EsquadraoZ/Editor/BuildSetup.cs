// =====================================================================
//  ESQUADRÃO Z - preparação da compilação na nuvem (Unity Build Automation)
//  No painel da Unity, em "Pre-export method", use:  EsquadraoZ.BuildSetup.PreExport
//  Também pode ser chamado pelo menu: EsquadraoZ > Preparar compilação Android
// =====================================================================
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EsquadraoZ
{
    public static class BuildSetup
    {
        const string ScenePath = "Assets/EsquadraoZ/Main.unity";

        [MenuItem("EsquadraoZ/Preparar compilação Android")]
        public static void PreExport()
        {
            // cena vazia com câmera e luz: o jogo se monta sozinho ao iniciar
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Esquadrao Z";
            PlayerSettings.productName = "Esquadrão Z";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.esquadraoz.jogo");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // o jogo lê toques pelo sistema clássico de entrada (Input Manager)
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings != null && settings.Length > 0)
            {
                var so = new SerializedObject(settings[0]);
                var input = so.FindProperty("activeInputHandler");
                if (input != null) { input.intValue = 0; so.ApplyModifiedProperties(); }
            }
            // garante que os shaders usados por código entrem no APK (senão tudo fica rosa)
            var gfx = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gfx != null && gfx.Length > 0)
            {
                var gso = new SerializedObject(gfx[0]);
                var arr = gso.FindProperty("m_AlwaysIncludedShaders");
                if (arr != null)
                {
                    // remove shaders internos (DontSave) que quebram a compilação
                    for (int i = arr.arraySize - 1; i >= 0; i--)
                    {
                        var o = arr.GetArrayElementAtIndex(i).objectReferenceValue;
                        if (o != null && (o.hideFlags & HideFlags.DontSave) != 0)
                            arr.DeleteArrayElementAtIndex(i);
                    }
                    foreach (var name in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Legacy Shaders/Diffuse", "Mobile/Diffuse", "Unlit/Color" })
                    {
                        var sh = Shader.Find(name);
                        if (sh == null || (sh.hideFlags & HideFlags.DontSave) != 0) continue;
                        bool has = false;
                        for (int i = 0; i < arr.arraySize; i++)
                            if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { has = true; break; }
                        if (has) continue;
                        arr.InsertArrayElementAtIndex(arr.arraySize);
                        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                    }
                    gso.ApplyModifiedProperties();
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("EsquadraoZ: compilação Android preparada.");
        }
    }
}
#endif
