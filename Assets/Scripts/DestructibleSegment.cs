using UnityEngine;
using UnityEngine.Rendering;

public class DestructibleSegment : MonoBehaviour
{
    public bool IsBreakable { get; private set; }
    public bool IsBroken { get; private set; }

    private Material brokenPortalMaterial;
    private DestructibleRoomManager roomManager;
    private MeshCollider meshCollider;
    private MeshRenderer meshRenderer;
    private MeshFilter meshFilter;

    public void Initialize(
        bool isBreakable,
        Material intactMaterial,
        Material portalMaterial,
        DestructibleRoomManager manager)
    {
        IsBreakable = isBreakable;
        IsBroken = false;
        brokenPortalMaterial = portalMaterial;
        roomManager = manager;

        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshCollider = GetComponent<MeshCollider>();

        if (meshRenderer != null)
        {
            if (intactMaterial != null)
            {
                meshRenderer.sharedMaterial = intactMaterial;
            }
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }

    public void Break(Vector3 hitPoint)
    {
        if (!IsBreakable || IsBroken)
        {
            return;
        }

        IsBroken = true;

        if (meshCollider != null)
        {
            meshCollider.enabled = false;
        }

        if (meshRenderer != null && brokenPortalMaterial != null)
        {
            meshRenderer.sharedMaterial = brokenPortalMaterial;
        }

        if (roomManager != null)
        {
            if (meshFilter != null)
            {
                roomManager.RegisterBrokenMesh(meshFilter);
            }
            roomManager.OnSegmentBroken(this, hitPoint);
        }
    }

    public Bounds GetWorldBounds()
    {
        if (meshRenderer != null)
        {
            return meshRenderer.bounds;
        }
        return new Bounds(transform.position, Vector3.zero);
    }

    private void OnDestroy()
    {
        if (IsBroken && roomManager != null && meshFilter != null)
        {
            roomManager.UnregisterBrokenMesh(meshFilter);
        }
    }
}
