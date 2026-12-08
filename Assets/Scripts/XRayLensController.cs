using System.Collections.Generic;
using Meta.XR.EnvironmentDepth;
using UnityEngine;

public class XRayLensController : MonoBehaviour
{
    public MeshFilter lensMaskMeshFilter;
    public EnvironmentDepthManager environmentDepthManager;

    private bool isRegistered = false;

    private void OnEnable()
    {
        RegisterLensMask();
    }

    private void Start()
    {
        RegisterLensMask();
    }

    private void OnDisable()
    {
        UnregisterLensMask();
    }

    private void OnDestroy()
    {
        UnregisterLensMask();
    }

    private void RegisterLensMask()
    {
        if (isRegistered || lensMaskMeshFilter == null)
        {
            return;
        }

        if (environmentDepthManager == null)
        {
            environmentDepthManager = FindFirstObjectByType<EnvironmentDepthManager>();
        }

        if (environmentDepthManager == null)
        {
            return;
        }

        if (environmentDepthManager.MaskMeshFilters == null)
        {
            environmentDepthManager.MaskMeshFilters = new List<MeshFilter>();
        }

        if (!environmentDepthManager.MaskMeshFilters.Contains(lensMaskMeshFilter))
        {
            environmentDepthManager.MaskMeshFilters.Add(lensMaskMeshFilter);
        }

        isRegistered = true;
    }

    private void UnregisterLensMask()
    {
        if (!isRegistered || lensMaskMeshFilter == null)
        {
            return;
        }

        if (environmentDepthManager != null && environmentDepthManager.MaskMeshFilters != null)
        {
            environmentDepthManager.MaskMeshFilters.Remove(lensMaskMeshFilter);
        }

        isRegistered = false;
    }
}
