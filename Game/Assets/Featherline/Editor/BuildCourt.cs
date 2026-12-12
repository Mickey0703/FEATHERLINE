using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
            const string path="Assets/Featherline/ArenaPipeline.asset";
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(!pipeline){
                var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset");
                if(!renderer)throw new Exception("URP renderer missing");
                pipeline=UniversalRenderPipelineAsset.Create(renderer);
                pipeline.shadowDistance=28;
                pipeline.msaaSampleCount=2;
                pipeline.supportsHDR=false;
                AssetDatabase.CreateAsset(pipeline,path);
            }
            GraphicsSettings.defaultRenderPipeline=pipeline;
            view.lineShader = Shader.Find("Universal Render Pipeline/Unlit");
            if(view.lineShader==null)throw new Exception("Line shader missing");
            // Keep the built-in shader referenced even when stripping unused variants.
            view.courtShader = Shader.Find("Universal Render Pipeline/Lit");
            if (view.courtShader == null) throw new Exception("URP Lit shader missing");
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
            PlayerSettings.bundleVersion="0.4.1";
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Comfort"));
            Directory.CreateDirectory(dir);
            BuildReport report=BuildPipeline.BuildPlayer(new[]{ScenePath}, Path.Combine(dir,"FEATHERLINE.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
            Debug.Log("FEATHERLINE_BUILD_OK "+report.summary.outputPath);
        }
    }
}
