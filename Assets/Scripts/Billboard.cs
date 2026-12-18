using UnityEngine;

/// <summary>
/// Keeps a World Space UI element facing the main camera and assigns its Event Camera automatically.
/// </summary>
public class Billboard : MonoBehaviour
{
    private Camera _mainCamera;

    private void Start()
    {
        _mainCamera = Camera.main;

        if (_mainCamera != null && TryGetComponent(out Canvas canvas) && canvas.renderMode == RenderMode.WorldSpace)
        {
            if (canvas.worldCamera == null)
            {
                canvas.worldCamera = _mainCamera;
            }
        }
    }

    private void LateUpdate()
    {
        if (_mainCamera == null)
        {
            return;
        }

        transform.LookAt(transform.position + _mainCamera.transform.forward);
    }
}
