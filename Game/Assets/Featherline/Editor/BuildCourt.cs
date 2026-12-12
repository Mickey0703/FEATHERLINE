using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Featherline.Editor
{
    public static class BuildCourt
    {
        const string ScenePath = "Assets/Featherline/FlightCourt.unity";

        [MenuItem("FEATHERLINE/Create flight court")]
        public static void Create()
        {
            bool exists=File.Exists(ScenePath);
            Scene scene = exists ? EditorSceneManager.OpenScene(ScenePath) :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = exists ? UnityEngine.Object.FindFirstObjectByType<CourtView>() :
                new GameObject("Flight court").AddComponent<CourtView>();
            view.lineShader = Shader.Find("Unlit/Color");
            if(view.lineShader==null)throw new Exception("Line shader missing");
            // Keep the built-in shader referenced even when stripping unused variants.
            view.courtShader = Shader.Find("Standard");
            if (view.courtShader == null) throw new Exception("Standard shader missing");
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
            EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
        }

        [MenuItem("FEATHERLINE/Build Windows flight court")]
        public static void Windows()
        {
            Create();
            PlayerSettings.companyName = "FEATHERLINE";
            PlayerSettings.productName = "FEATHERLINE";
            PlayerSettings.defaultScreenWidth=1440;
            PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.bundleVersion="0.2.0";
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Training"));
            Directory.CreateDirectory(dir);
            BuildReport report=BuildPipeline.BuildPlayer(new[]{ScenePath}, Path.Combine(dir,"FEATHERLINE.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
            Debug.Log("FEATHERLINE_BUILD_OK "+report.summary.outputPath);
        }
    }
}
