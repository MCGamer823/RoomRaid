using UnityEngine;

public class LaserManager : MonoBehaviour
{
    public float lifetime = 10f;

    public GameObject laser;

    public bool canBreakMesh = false;

    public bool pierceOnBreak = false;

    private Vector3 previousPosition;
    private bool consumed = false;

    void Start()
    {
        previousPosition = transform.position;
        Destroy(laser, lifetime);
    }

    void FixedUpdate()
    {
        if (consumed)
        {
            return;
        }

        Vector3 currentPosition = transform.position;
        Vector3 delta = currentPosition - previousPosition;
        float dist = delta.magnitude;

        // Prevent fast lasers from tunneling through thin scanned wall/object meshes
        if (dist > 0.001f && Physics.Raycast(previousPosition, delta / dist, out RaycastHit hit, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.CompareTag("antilaser"))
            {
                DestructibleSegment segment = hit.collider.GetComponent<DestructibleSegment>();
                if (segment != null)
                {
                    HandleSegmentHit(segment, hit.point);
                }
            }
        }

        previousPosition = currentPosition;
    }

    void OnTriggerEnter(Collider other)
    {
        if (consumed || other.CompareTag("antilaser"))
        {
            return;
        }

        DestructibleSegment segment = other.GetComponent<DestructibleSegment>();
        if (segment != null)
        {
            HandleSegmentHit(segment, transform.position);
            return;
        }

        consumed = true;
        Destroy(laser);
    }

    private void HandleSegmentHit(DestructibleSegment segment, Vector3 hitPoint)
    {
        if (canBreakMesh && segment.IsBreakable && !segment.IsBroken)
        {
            segment.Break(hitPoint);
            if (pierceOnBreak)
            {
                return;
            }
        }

        consumed = true;
        Destroy(laser);
    }

    public bool CanBreakMesh()
    {
        return canBreakMesh;
    }
}
