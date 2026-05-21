using UnityEngine;

public sealed class MultiDisplayActivator : MonoBehaviour
{
    [Header("Cameras in display order")]
    [SerializeField] private Camera[] cameras;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    private void Awake()
    {
        ActivateDisplays();
        AssignCameras();
    }

    private void ActivateDisplays()
    {
        int displayCount = Display.displays.Length;

        if (logDebug)
        {
            Debug.Log($"[MultiDisplayActivator] Connected displays: {displayCount}");
        }

        for (int i = 1; i < displayCount; i++)
        {
            Display.displays[i].Activate();

            if (logDebug)
            {
                Debug.Log($"[MultiDisplayActivator] Activated Display {i + 1}");
            }
        }
    }

    private void AssignCameras()
    {
        if (cameras == null)
        {
            return;
        }

        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null)
            {
                continue;
            }

            cameras[i].targetDisplay = i;

            if (logDebug)
            {
                Debug.Log($"[MultiDisplayActivator] {cameras[i].name} -> Display {i + 1}");
            }
        }
    }
}