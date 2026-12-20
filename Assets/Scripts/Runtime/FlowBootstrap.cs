using UnityEngine;

namespace FLow
{
    // Attached to the single Game scene. The scene itself needs no serialized art.
    public sealed class FlowBootstrap : MonoBehaviour
    {
        private static FlowGame instance;
        [SerializeField, HideInInspector] private bool directApk;
        private void Awake()
        {
            if (instance != null) return;
            if (Camera.main == null)
            {
                var cameraObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObj.tag = "MainCamera";
                cameraObj.transform.position = new Vector3(0, 0, -10);
                var cam = cameraObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.314f, 0.314f, 0.314f, 1f);
                cam.orthographic = true;
                DontDestroyOnLoad(cameraObj);
            }
            CreateGame(directApk);
        }

        internal static void CreateGame(bool directApk)
        {
            instance = new GameObject("FLow - Gameplay Controller").AddComponent<FlowGame>();
#if UNITY_ANDROID && !UNITY_EDITOR
            instance.TestMode = directApk;
#endif
            DontDestroyOnLoad(instance.gameObject);
        }

#if UNITY_EDITOR
        // Stamp only the build's scene copy. The installed Android package may
        // itself be an APK generated from a bundle, so don't inspect it at runtime.
        internal void ConfigureBuild(UnityEditor.BuildTarget target, string output, bool appBundle)
        {
            directApk = target == UnityEditor.BuildTarget.Android && !appBundle &&
                string.Equals(System.IO.Path.GetExtension(output), ".apk", System.StringComparison.OrdinalIgnoreCase);
        }
#endif
    }

#if UNITY_EDITOR
    public sealed class FlowTestBuildProcessor : UnityEditor.Build.IProcessSceneWithReport
    {
        public int callbackOrder => 0;
        public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
        {
            if (report == null) return;
            var build = report.summary;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var bootstrap in root.GetComponentsInChildren<FlowBootstrap>(true))
                    bootstrap.ConfigureBuild(build.platform, build.outputPath, UnityEditor.EditorUserBuildSettings.buildAppBundle);
        }
    }
#endif
}
