using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine.Editor
{
    public static class BuildCourt
    {
        const string ScenePath = "Assets/FeatherLine/FlightCourt.unity";

        [MenuItem("FeatherLine/Create flight court")]
        public static void Create()
        {
            bool exists=File.Exists(ScenePath);
            Scene scene = exists ? EditorSceneManager.OpenScene(ScenePath) :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = exists ? UnityEngine.Object.FindAnyObjectByType<CourtView>() :
                new GameObject("Flight court").AddComponent<CourtView>();
            const string path="Assets/FeatherLine/ArenaPipeline.asset";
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
            EnsureDetailRenderer(pipeline);
            ConfigureUpscaling(pipeline);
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

        public static void PrepareUpscaling(){
            ConfigureUpscaling(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/FeatherLine/ArenaPipeline.asset"));
            AssetDatabase.SaveAssets();
        }

        static void ConfigureUpscaling(UniversalRenderPipelineAsset pipeline){
#if !UNITY_STANDALONE_OSX
            var config=new SerializedObject(pipeline);
            config.FindProperty("m_ScalingMode").enumValueIndex=1;
            var priority=config.FindProperty("m_UpscalerPriority");
            string[] ids={DLSSIUpscaler.registeredId,FSR4IUpscaler.registeredId,FSR3IUpscaler.registeredId,"apple.metalfx-temporal","unity.auto"};
            string[] names={DLSSIUpscaler.registeredName,FSR4IUpscaler.registeredName,FSR3IUpscaler.registeredName,"MetalFX Temporal","Auto (Bilinear or Nearest-Neighbor)"};
            priority.arraySize=ids.Length;
            for(int i=0;i<ids.Length;i++){
                var item=priority.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("upscalerId").stringValue=ids[i];
                item.FindPropertyRelative("upscalerName").stringValue=names[i];
            }
            config.ApplyModifiedPropertiesWithoutUndo();
            Add<DLSSOptions>("DLSS",ids[0]);
            Add<FSR4Options>("FSR4",ids[1]);
            Add<FSR3Options>("FSR3",ids[2]);
            void Add<T>(string name,string id) where T:UpscalerOptions{
                if(pipeline.upscalerOptions.Exists(o=>o is T))return;
                var options=ScriptableObject.CreateInstance<T>();
                options.name=name;
                options.upscalerId=id;
                AssetDatabase.AddObjectToAsset(options,pipeline);
                pipeline.upscalerOptions.Add(options);
                EditorUtility.SetDirty(pipeline);
            }
#endif
        }

        // Leave the package renderer intact for competitive and standard quality.
        static void EnsureDetailRenderer(UniversalRenderPipelineAsset pipeline)
        {
            const string path="Assets/FeatherLine/DetailRenderer.asset";
            var detail=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if(!detail){
                var original=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset");
                detail=UnityEngine.Object.Instantiate(original);
                detail.name="DetailRenderer";
                AssetDatabase.CreateAsset(detail,path);
                var ao=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ao.name="Court occlusion";
                var settings=new SerializedObject(ao);
                var values=settings.FindProperty("m_Settings");
                // Reconstruct normals from depth to include the custom court and kit shaders.
                values.FindPropertyRelative("AfterOpaque").boolValue=true;
                values.FindPropertyRelative("Source").enumValueIndex=0;
                values.FindPropertyRelative("NormalSamples").enumValueIndex=2;
                values.FindPropertyRelative("AOMethod").enumValueIndex=1;
                values.FindPropertyRelative("Intensity").floatValue=1.68f;
                values.FindPropertyRelative("Radius").floatValue=.114f;
                values.FindPropertyRelative("Falloff").floatValue=22;
                values.FindPropertyRelative("Samples").enumValueIndex=0;
                settings.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.AddObjectToAsset(ao,detail);
                detail.rendererFeatures.Add(ao);
                EditorUtility.SetDirty(detail);
            }
            if(!detail.rendererFeatures.Exists(f=>f is ResolutionProbe)){
                var probe=ScriptableObject.CreateInstance<ResolutionProbe>();
                probe.name="Resolution readings";
                AssetDatabase.AddObjectToAsset(probe,detail);
                detail.rendererFeatures.Add(probe);
                EditorUtility.SetDirty(detail);
            }
            var config=new SerializedObject(pipeline);
            var renderers=config.FindProperty("m_RendererDataList");
            if(renderers.arraySize<2)renderers.arraySize=2;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue=detail;
            config.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("FeatherLine/Build macOS Universal")]
        public static void Mac(){
            var args=Environment.GetCommandLineArgs();
            string directory=Array.IndexOf(args,"-rallyPreview")>=0?"RallyMac":
                Array.IndexOf(args,"-upscalePreview")>=0?"MetalFX09":"Mac092";
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds",directory));
            Directory.CreateDirectory(folder);
#if UNITY_STANDALONE_OSX
            UnityEditor.OSXStandalone.UserBuildSettings.architecture=UnityEditor.Build.OSArchitecture.x64ARM64;
#endif
            var target=UnityEditor.Build.NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.Mono2x);
            // DLSS and FSR option subassets have Windows-only script types. Keep them
            // out of the Mac player, without editing the shared pipeline on disk.
            var original=GraphicsSettings.defaultRenderPipeline;
            var mac=UnityEngine.Object.Instantiate((UniversalRenderPipelineAsset)original);
            mac.upscalerOptions.Clear();
            var config=new SerializedObject(mac);
            var priority=config.FindProperty("m_UpscalerPriority");
            for(int i=priority.arraySize-1;i>=0;i--){
                string id=priority.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerId").stringValue;
                if(id!="apple.metalfx-temporal" && id!="unity.auto")priority.DeleteArrayElementAtIndex(i);
            }
            config.ApplyModifiedPropertiesWithoutUndo();
            var path=AssetDatabase.GenerateUniqueAssetPath("Assets/FeatherLine/MacBuildPipeline.asset");
            AssetDatabase.CreateAsset(mac,path);
            try{
                GraphicsSettings.defaultRenderPipeline=mac;
                var report=BuildPipeline.BuildPlayer(new[]{ScenePath},Path.Combine(folder,"FeatherLine.app"),
                    BuildTarget.StandaloneOSX,BuildOptions.None);
                if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
                Debug.Log("MAC_BUILD_OK "+report.summary.outputPath);
            }finally{
                GraphicsSettings.defaultRenderPipeline=original;
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("FeatherLine/Build Windows flight court")]
        public static void Windows()
        {
            Create();
            PlayerSettings.companyName = "FeatherLine";
            PlayerSettings.productName = "FeatherLine 6.7";
            PlayerSettings.defaultScreenWidth=1440;
            PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.bundleVersion="0.9.2";
            string target="Release092";
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds",target));
            Directory.CreateDirectory(dir);
            BuildReport report=BuildPipeline.BuildPlayer(new[]{ScenePath}, Path.Combine(dir,"FeatherLine.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
            Debug.Log("FeatherLine_BUILD_OK "+report.summary.outputPath);
        }
    }
}
