using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace GhostLab.Editor
{
    public static class GhostLabSetup
    {
        const string ScenePath = "Assets/GhostLab/Scenes/GhostLabMain.unity";
        const string OwnedRoot = "__GhostLabOwned";
        [MenuItem("GhostLab/Set up owned scene")]
        public static void Setup()
        {
            Directory.CreateDirectory("Assets/GhostLab/Scenes");
            Directory.CreateDirectory("Assets/GhostLab/Content");
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var owned = scene.GetRootGameObjects().FirstOrDefault(go => go.name == OwnedRoot);
            if (owned != null) UnityEngine.Object.DestroyImmediate(owned);
            var root = new GameObject(OwnedRoot);
            var cameraObject = new GameObject("XR Camera"); cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(root.transform,false);
            cameraObject.transform.localPosition = new Vector3(0,1.2f,0);
            cameraObject.transform.localRotation = Quaternion.Euler(25,0,0);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.070f,.099f,.085f);
            camera.nearClipPlane = .025f; camera.farClipPlane = 25;
            camera.fieldOfView = 70; camera.allowHDR = false;
            cameraObject.AddComponent<AudioListener>();
            var tracking = cameraObject.AddComponent<TrackedPoseDriver>();
            tracking.positionInput = new InputActionProperty(new InputAction("Head position",InputActionType.Value,"<XRHMD>/centerEyePosition"));
            tracking.rotationInput = new InputActionProperty(new InputAction("Head rotation",InputActionType.Value,"<XRHMD>/centerEyeRotation"));
            tracking.trackingStateInput = new InputActionProperty(new InputAction("Head tracking",InputActionType.Value,"<XRHMD>/trackingState"));
            var view = root.AddComponent<WorkbenchView>();
            view.surfaceShader = Shader.Find("Universal Render Pipeline/Unlit");
            view.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (view.surfaceShader == null || view.font == null) throw new BuildFailedException("Shader or bundled font is missing.");
            var input = root.AddComponent<HandInputAdapter>(); input.trackingSpace = root.transform; input.view = view;
            var app = root.AddComponent<GhostLabApp>(); app.headCamera = camera; app.view = view; app.hands = input;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.34f,.37f,.35f);
            var desktopXR = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (desktopXR != null) { desktopXR.InitManagerOnStart = false; EditorUtility.SetDirty(desktopXR); }
            var androidXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            var cameraFeature = androidXR?.GetFeature<ARCameraFeature>();
            var sessionFeature = androidXR?.GetFeature<ARSessionFeature>();
            if (cameraFeature == null || sessionFeature == null)
                throw new BuildFailedException("Quest passthrough or session OpenXR feature is missing.");
            sessionFeature.enabled = true;
            cameraFeature.enabled = true;
            EditorUtility.SetDirty(sessionFeature);
            EditorUtility.SetDirty(cameraFeature);
            ConfigureRendering();
            PlayerSettings.companyName = "GhostLab";
            PlayerSettings.productName = "GhostLab";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.ghostlab.workbench");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.bundleVersionCode = 27;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.bundleVersion = "0.6.10";
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) };
            AssetDatabase.SaveAssets();
            Debug.Log("GhostLab owned scene configured.");
        }
        static void ConfigureRendering(int samples=4)
        {
            const string rendererPath = "Assets/GhostLab/Content/GhostLabRenderer.asset";
            const string pipelinePath = "Assets/GhostLab/Content/GhostLabPipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer,rendererPath);
            }
            renderer.intermediateTextureMode = IntermediateTextureMode.Auto;
            EditorUtility.SetDirty(renderer);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline,pipelinePath);
            }
            pipeline.supportsHDR = false; pipeline.msaaSampleCount = samples; pipeline.renderScale = 1;
            pipeline.supportsCameraDepthTexture = false; pipeline.supportsCameraOpaqueTexture = false;
            pipeline.shadowDistance = 0;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int quality = 0; quality < QualitySettings.names.Length; quality++)
            {
                QualitySettings.SetQualityLevel(quality);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.antiAliasing = samples;
            }
            EditorUtility.SetDirty(pipeline);
        }
        [MenuItem("GhostLab/Build Android APK")]
        public static void Build()
        {
            Setup();
            BuildApk("Builds/GhostLab.apk");
        }
        // Store builds take the signing key from the environment, so no key path or secret
        // is left in ProjectSettings. Without these variables the build stops instead of
        // falling back to the debug certificate, which the store rejects.
        public static void BuildRelease()
        {
            string keystore = Environment.GetEnvironmentVariable("GHOSTLAB_KEYSTORE");
            string alias = Environment.GetEnvironmentVariable("GHOSTLAB_KEY_ALIAS");
            string storePass = Environment.GetEnvironmentVariable("GHOSTLAB_KEYSTORE_PASS");
            string keyPass = Environment.GetEnvironmentVariable("GHOSTLAB_KEY_PASS");
            if (string.IsNullOrEmpty(keyPass)) keyPass = storePass;
            if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore) ||
                string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(storePass))
                throw new BuildFailedException(
                    "Store build needs GHOSTLAB_KEYSTORE (existing file), GHOSTLAB_KEY_ALIAS and GHOSTLAB_KEYSTORE_PASS.");
            Setup();
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(keystore);
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                EditorUserBuildSettings.development = false;
                BuildApk("Builds/GhostLab-"+PlayerSettings.bundleVersion+"-store.apk");
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
                AssetDatabase.SaveAssets();
            }
        }
        public static void BuildAa2Comparison()
        {
            Setup();
            try
            {
                ConfigureRendering(2); AssetDatabase.SaveAssets();
                BuildApk("Builds/GhostLab-"+PlayerSettings.bundleVersion+"-aa2-test.apk");
            }
            finally { ConfigureRendering(); AssetDatabase.SaveAssets(); }
        }
        static void BuildApk(string destination)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Select the Android build target.");
            Directory.CreateDirectory("Builds");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, target = BuildTarget.Android,
                locationPathName = destination, options = BuildOptions.None
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("GhostLab build failed with "+result.summary.totalErrors+" errors.");
            Debug.Log("GHOSTLAB_BUILD_PASS "+Path.GetFullPath(destination)+" samples="+QualitySettings.antiAliasing);
        }
    }
}
