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
            AssetDatabase.SaveAssets();
            Debug.Log("EsquadraoZ: compilação Android preparada.");
        }
    }
}
#endif
