using System.Collections.Generic;
using Meta.XR.EnvironmentDepth;
using Meta.XR.MRUtilityKit;
using UnityEngine;

public class DestructibleRoomManager : MonoBehaviour
{
    [Header("References")]
    public DestructibleGlobalMeshSpawner destructibleSpawner;
    public EnvironmentDepthManager environmentDepthManager;

    [Header("Materials")]
    public Material intactPassthroughMaterial;
    public Material brokenPortalMaterial;

    [Header("Breaking Settings")]
    [Tooltip("0 breaks only the exact chunk hit. Increase (e.g. 0.25) to also shatter neighboring chunks.")]
    public float extraBreakRadius = 0f;

    [Header("Depth Occlusion Masking")]
    [Range(0f, 0.5f)]
    [Tooltip("Controls how far forward the depth mask pushes to avoid flickering at broken wall/object edges (Meta default: 0.1).")]
    public float maskBias = 0.3f;

    [Header("Break Feedback (Optional)")]
    public GameObject breakEffectPrefab;
    public AudioClip breakSound;
    [Range(0f, 1f)]
    public float breakSoundVolume = 0.8f;

    private readonly List<GameObject> rawSegments = new List<GameObject>();
    private readonly List<DestructibleSegment> activeSegments = new List<DestructibleSegment>();
    private readonly List<MeshFilter> registeredBrokenMeshes = new List<MeshFilter>();
    private Material defaultBurstMaterial;
    private bool isBreakingNeighbors = false;

    private void Awake()
    {
        if (destructibleSpawner == null)
        {
            destructibleSpawner = GetComponent<DestructibleGlobalMeshSpawner>();
        }

        if (environmentDepthManager == null)
        {
            environmentDepthManager = FindFirstObjectByType<EnvironmentDepthManager>();
        }

        if (destructibleSpawner != null && intactPassthroughMaterial != null)
        {
            destructibleSpawner.GlobalMeshMaterial = intactPassthroughMaterial;
        }

        ApplyMaskBias();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            ApplyMaskBias();
        }
    }

    public void ApplyMaskBias()
    {
        if (environmentDepthManager != null)
        {
            environmentDepthManager.MaskBias = maskBias;
        }
    }

    private void OnEnable()
    {
        if (destructibleSpawner != null)
        {
            destructibleSpawner.OnDestructibleMeshCreated.AddListener(HandleDestructibleMeshCreated);
        }
    }

    private void OnDisable()
    {
        if (destructibleSpawner != null)
        {
            destructibleSpawner.OnDestructibleMeshCreated.RemoveListener(HandleDestructibleMeshCreated);
        }
    }

    private void OnDestroy()
    {
        if (environmentDepthManager != null && environmentDepthManager.MaskMeshFilters != null)
        {
            for (int i = 0; i < registeredBrokenMeshes.Count; i++)
            {
                environmentDepthManager.MaskMeshFilters.Remove(registeredBrokenMeshes[i]);
            }
        }
        registeredBrokenMeshes.Clear();

        if (defaultBurstMaterial != null)
        {
            Destroy(defaultBurstMaterial);
            defaultBurstMaterial = null;
        }
    }

    public void HandleDestructibleMeshCreated(DestructibleMeshComponent destructibleMesh)
    {
        if (destructibleMesh == null)
        {
            return;
        }

        if (environmentDepthManager == null)
        {
            environmentDepthManager = FindFirstObjectByType<EnvironmentDepthManager>();
        }

        rawSegments.Clear();
        activeSegments.Clear();
        destructibleMesh.GetDestructibleMeshSegments(rawSegments);

        GameObject reservedSegment = destructibleMesh.ReservedSegment;

        for (int i = 0; i < rawSegments.Count; i++)
        {
            GameObject segmentObj = rawSegments[i];
            if (segmentObj == null)
            {
                continue;
            }

            if (segmentObj.GetComponent<MeshCollider>() == null)
            {
                segmentObj.AddComponent<MeshCollider>();
            }

            bool isBreakable = segmentObj != reservedSegment;

            DestructibleSegment segment = segmentObj.GetComponent<DestructibleSegment>();
            if (segment == null)
            {
                segment = segmentObj.AddComponent<DestructibleSegment>();
            }

            segment.Initialize(isBreakable, intactPassthroughMaterial, brokenPortalMaterial, this);
            activeSegments.Add(segment);
        }
    }

    public void RegisterBrokenMesh(MeshFilter meshFilter)
    {
        if (meshFilter == null)
        {
            return;
        }

        if (environmentDepthManager == null)
        {
            environmentDepthManager = FindFirstObjectByType<EnvironmentDepthManager>();
        }

        if (environmentDepthManager != null)
        {
            ApplyMaskBias();

            if (environmentDepthManager.MaskMeshFilters == null)
            {
                environmentDepthManager.MaskMeshFilters = new List<MeshFilter>();
            }

            if (!environmentDepthManager.MaskMeshFilters.Contains(meshFilter))
            {
                environmentDepthManager.MaskMeshFilters.Add(meshFilter);
            }

            if (!registeredBrokenMeshes.Contains(meshFilter))
            {
                registeredBrokenMeshes.Add(meshFilter);
            }
        }
    }

    public void UnregisterBrokenMesh(MeshFilter meshFilter)
    {
        if (meshFilter == null)
        {
            return;
        }

        registeredBrokenMeshes.Remove(meshFilter);
        if (environmentDepthManager != null && environmentDepthManager.MaskMeshFilters != null)
        {
            environmentDepthManager.MaskMeshFilters.Remove(meshFilter);
        }
    }

    public void OnSegmentBroken(DestructibleSegment brokenSegment, Vector3 hitPoint)
    {
        if (!isBreakingNeighbors)
        {
            SpawnBreakFeedback(hitPoint);

            if (extraBreakRadius > 0f)
            {
                isBreakingNeighbors = true;
                float sqrRadius = extraBreakRadius * extraBreakRadius;
                for (int i = 0; i < activeSegments.Count; i++)
                {
                    DestructibleSegment other = activeSegments[i];
                    if (other == null || other == brokenSegment || !other.IsBreakable || other.IsBroken)
                    {
                        continue;
                    }

                    Vector3 closest = other.GetWorldBounds().ClosestPoint(hitPoint);
                    if ((closest - hitPoint).sqrMagnitude <= sqrRadius)
                    {
                        other.Break(hitPoint);
                    }
                }
                isBreakingNeighbors = false;
            }
        }
    }

    private void SpawnBreakFeedback(Vector3 hitPoint)
    {
        if (breakSound != null)
        {
            AudioSource.PlayClipAtPoint(breakSound, hitPoint, breakSoundVolume);
        }

        if (breakEffectPrefab != null)
        {
            GameObject fx = Instantiate(breakEffectPrefab, hitPoint, Quaternion.identity);
            Destroy(fx, 2f);
            return;
        }

        SpawnDefaultBurst(hitPoint);
    }

    private void SpawnDefaultBurst(Vector3 hitPoint)
    {
        GameObject burstObj = new GameObject("BreakBurst");
        burstObj.transform.position = hitPoint;

        ParticleSystem ps = burstObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.85f, 1.0f, 1f),
            new Color(0.75f, 0.45f, 1.0f, 1f));
        main.gravityModifier = 0.25f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;

        ParticleSystemRenderer psr = burstObj.GetComponent<ParticleSystemRenderer>();
        if (defaultBurstMaterial == null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (unlitShader == null)
            {
                unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (unlitShader != null)
            {
                defaultBurstMaterial = new Material(unlitShader);
                defaultBurstMaterial.color = new Color(0.7f, 0.9f, 1f, 1f);
            }
        }
        if (defaultBurstMaterial != null)
        {
            psr.sharedMaterial = defaultBurstMaterial;
        }

        ps.Play();
        Destroy(burstObj, 1f);
    }
}
