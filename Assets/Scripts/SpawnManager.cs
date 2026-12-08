using System.Collections.Generic;
using UnityEngine;
using Meta.XR.MRUtilityKit;
using Unity.VisualScripting;

public class SpawnManager : MonoBehaviour
{
    public GameObject ship;

    public Camera headCamera;

    public GameManager gameManager;

    public float loseTime;

    [Header("SpawnOutOfRoom Settings")]
    [Range(0f, 1f)]
    public float inRoomChance = 0.4f;

    [Range(0f, 1f)]
    public float inObjectChance = 0.3f;

    [Range(0f, 1f)]
    public float behindWallChance = 0.3f;

    public float minWallOffset = 0.4f;

    public float maxWallOffset = 1.0f;

    public float minWallEdgeMargin = 0.45f;

    private MRUKRoom room;

    private const MRUKAnchor.SceneLabels StructuralLabels =
        MRUKAnchor.SceneLabels.FLOOR |
        MRUKAnchor.SceneLabels.CEILING |
        MRUKAnchor.SceneLabels.WALL_FACE |
        MRUKAnchor.SceneLabels.GLOBAL_MESH |
        MRUKAnchor.SceneLabels.DOOR_FRAME |
        MRUKAnchor.SceneLabels.WINDOW_FRAME |
        MRUKAnchor.SceneLabels.INVISIBLE_WALL_FACE |
        MRUKAnchor.SceneLabels.INNER_WALL_FACE;

    // Update is called once per frame
    void Update()
    {
        if (MRUK.Instance != null)
        {
            room = MRUK.Instance.GetCurrentRoom();
        }
    }

    public void SpawnArmLength()
    {
        if (room != null) {
            bool validPos = false;
            Vector3 spawnPos = Vector3.zero;

            while (!validPos)
            {
                Vector3 headPos = headCamera.transform.position;
                spawnPos = (Vector3)room.GenerateRandomPositionInRoom(0.3f, true);

                Vector2 headXZ = new Vector2(headPos.x, headPos.z);
                Vector2 spawnXZ = new Vector2(spawnPos.x, spawnPos.z);
                float distance = Vector2.Distance(headXZ, spawnXZ);

                if (spawnPos != null && spawnPos.y <= headPos.y + 0.5f && distance >= 0.5f)
                {
                    validPos = true;
                }
            }

            GameObject spawnedShip = Instantiate(ship, spawnPos, Quaternion.identity);
            spawnedShip.GetComponent<ShipManager>().passThrough(loseTime, gameManager);
        }
    }

    public void SpawnInRoom()
    {
        if (room != null) {
            bool validPos = false;
            Vector3 spawnPos = Vector3.zero;

            while (!validPos)
            {
                Vector3 headPos = headCamera.transform.position;
                spawnPos = (Vector3)room.GenerateRandomPositionInRoom(0.3f, true);

                Vector2 headXZ = new Vector2(headPos.x, headPos.z);
                Vector2 spawnXZ = new Vector2(spawnPos.x, spawnPos.z);
                float distance = Vector2.Distance(headXZ, spawnXZ);

                if (spawnPos != null && distance >= 1f)
                {
                    validPos = true;
                }
            }

            GameObject spawnedShip = Instantiate(ship, spawnPos, Quaternion.identity);
            spawnedShip.GetComponent<ShipManager>().passThrough(loseTime, gameManager);
        }
    }

    public void SpawnOutOfRoom()
    {
        if (room == null)
        {
            return;
        }

        Vector3 headPos = headCamera.transform.position;
        Vector3 spawnPos = Vector3.zero;
        bool validPos = false;

        float totalWeight = Mathf.Max(0.0001f, inRoomChance + inObjectChance + behindWallChance);
        float roll = Random.value * totalWeight;

        if (roll < inRoomChance)
        {
            validPos = TryGetPositionInRoom(headPos, out spawnPos)
                || TryGetPositionBehindWall(headPos, out spawnPos)
                || TryGetPositionInObject(headPos, out spawnPos);
        }
        else if (roll < inRoomChance + inObjectChance)
        {
            validPos = TryGetPositionInObject(headPos, out spawnPos)
                || TryGetPositionBehindWall(headPos, out spawnPos)
                || TryGetPositionInRoom(headPos, out spawnPos);
        }
        else
        {
            validPos = TryGetPositionBehindWall(headPos, out spawnPos)
                || TryGetPositionInObject(headPos, out spawnPos)
                || TryGetPositionInRoom(headPos, out spawnPos);
        }

        if (validPos)
        {
            GameObject spawnedShip = Instantiate(ship, spawnPos, Quaternion.identity);
            spawnedShip.GetComponent<ShipManager>().passThrough(loseTime, gameManager);
        }
    }

    private bool IsFarEnoughFromHead(Vector3 headPos, Vector3 candidatePos, float minDistance = 1f)
    {
        Vector2 headXZ = new Vector2(headPos.x, headPos.z);
        Vector2 spawnXZ = new Vector2(candidatePos.x, candidatePos.z);
        return Vector2.Distance(headXZ, spawnXZ) >= minDistance;
    }

    private bool TryGetPositionInRoom(Vector3 headPos, out Vector3 spawnPos)
    {
        const int maxAttempts = 50;
        for (int i = 0; i < maxAttempts; i++)
        {
            Vector3? candidate = room.GenerateRandomPositionInRoom(0.3f, true);
            if (candidate.HasValue && IsFarEnoughFromHead(headPos, candidate.Value, 1f))
            {
                spawnPos = candidate.Value;
                return true;
            }
        }

        spawnPos = Vector3.zero;
        return false;
    }

    private bool TryGetPositionInObject(Vector3 headPos, out Vector3 spawnPos)
    {
        List<MRUKAnchor> validObjects = new List<MRUKAnchor>();
        foreach (MRUKAnchor anchor in room.Anchors)
        {
            if (anchor == null || !anchor.VolumeBounds.HasValue)
            {
                continue;
            }

            if ((anchor.Label & StructuralLabels) != 0)
            {
                continue;
            }

            Vector3 size = anchor.VolumeBounds.Value.size;
            if (size.x >= 0.15f && size.y >= 0.15f && size.z >= 0.15f)
            {
                validObjects.Add(anchor);
            }
        }

        if (validObjects.Count == 0)
        {
            spawnPos = Vector3.zero;
            return false;
        }

        const int maxAttempts = 40;
        for (int i = 0; i < maxAttempts; i++)
        {
            MRUKAnchor chosen = validObjects[Random.Range(0, validObjects.Count)];
            Bounds vb = chosen.VolumeBounds.Value;

            Vector3 margin = new Vector3(
                Mathf.Min(0.12f, vb.size.x * 0.25f),
                Mathf.Min(0.12f, vb.size.y * 0.25f),
                Mathf.Min(0.12f, vb.size.z * 0.25f)
            );

            Vector3 localPos = new Vector3(
                Random.Range(vb.min.x + margin.x, vb.max.x - margin.x),
                Random.Range(vb.min.y + margin.y, vb.max.y - margin.y),
                Random.Range(vb.min.z + margin.z, vb.max.z - margin.z)
            );

            Vector3 worldPos = chosen.transform.TransformPoint(localPos);

            // Offset slightly down so the balloon above the ship pivot stays tucked inside the object
            Vector3 worldCenter = chosen.transform.TransformPoint(vb.center);
            float worldHalfHeight =
                Mathf.Abs(chosen.transform.right.y * vb.extents.x) +
                Mathf.Abs(chosen.transform.up.y * vb.extents.y) +
                Mathf.Abs(chosen.transform.forward.y * vb.extents.z);
            float minWorldY = worldCenter.y - worldHalfHeight * 0.5f;
            worldPos.y = Mathf.Max(minWorldY, worldPos.y - 0.1f);

            if (IsFarEnoughFromHead(headPos, worldPos, 1f))
            {
                spawnPos = worldPos;
                return true;
            }
        }

        spawnPos = Vector3.zero;
        return false;
    }

    private bool TryGetPositionBehindWall(Vector3 headPos, out Vector3 spawnPos)
    {
        LabelFilter wallFilter = new LabelFilter(MRUKAnchor.SceneLabels.WALL_FACE);
        Bounds roomBounds = room.GetRoomBounds();
        float minY = roomBounds.min.y + 0.35f;
        float maxY = roomBounds.max.y - 0.5f;

        const int maxAttempts = 50;
        for (int i = 0; i < maxAttempts; i++)
        {
            if (!room.GenerateRandomPositionOnSurface(
                    MRUK.SurfaceType.VERTICAL,
                    minWallEdgeMargin,
                    wallFilter,
                    out Vector3 wallPos,
                    out Vector3 wallNormal))
            {
                continue;
            }

            // Wall normals in MRUK point inward into the room, so push along -wallNormal to go outside
            float offset = Random.Range(minWallOffset, maxWallOffset);
            Vector3 candidate = wallPos - wallNormal.normalized * offset;

            if (minY < maxY)
            {
                candidate.y = Mathf.Clamp(candidate.y, minY, maxY);
            }

            if (!room.IsPositionInRoom(candidate) && IsFarEnoughFromHead(headPos, candidate, 1f))
            {
                spawnPos = candidate;
                return true;
            }
        }

        spawnPos = Vector3.zero;
        return false;
    }
}
