
/* Summary
 * Manages the Cinemachine cameras in the scene.
 * Authored by Britt Boughan 10/19/2026
 */

using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachineBrain))]
public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance;

    public static Action NewActiveCamera;

    [Tooltip("Add all virtual cameras from the scene to this list.")]
    [SerializeField]
    private List<CinemachineCamera> virtualCameras = new();

    private Dictionary<string, CinemachineCamera>
        virtualCameraAccess = new Dictionary<string, CinemachineCamera>();

    private CinemachineCamera activeCamera;

    private void Awake()
    {
        Instance = this;

        foreach (CinemachineCamera cam in virtualCameras)
        {
            virtualCameraAccess.Add(cam.name, cam);
        }

        // Start with the player's camera.
        UpdateCamera("Character Camera");
    }

    public bool CheckForCamera(string test)
    {
        if (virtualCameraAccess.ContainsKey(test))
            return true;

        return false;
    }

    public bool CheckifActiveCamera(string name)
    {
        virtualCameraAccess.TryGetValue(name, out var testCamera);

        //Debug.Log(activeCamera + " " + testCamera);
        if (testCamera == activeCamera)
            return true;

        return false;
    }

    public void UpdateCamera(string camera)
    {
        if (virtualCameraAccess.ContainsKey(camera))
        {
            foreach (CinemachineCamera cam in virtualCameras)
            {
                cam.Priority = 0;
            }

            activeCamera = virtualCameraAccess[camera];
            activeCamera.Priority = 10;

            NewActiveCamera?.Invoke();
        }
        else
        {
            Debug.Log(
                $"Camera {camera} does not exist in list of cameras."
            );
        }
    }

    public void CameraDeleted(string camera)
    {
        if (virtualCameraAccess.ContainsKey(camera))
            virtualCameraAccess.Remove(camera);
        else
            Debug.Log(
                $"Camera {camera} is not in the camera list."
            );
    }
}
