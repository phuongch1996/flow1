using UnityEngine;

namespace FLow
{
    // Attached to the single Game scene. The scene itself needs no serialized art.
    public sealed class FlowBootstrap : MonoBehaviour
    {
        private static FlowGame instance;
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
            instance = new GameObject("FLow - Gameplay Controller").AddComponent<FlowGame>();
            DontDestroyOnLoad(instance.gameObject);
        }
    }
}
