using UnityEngine;
using Meta.XR.MRUtilityKit;
using Unity.VisualScripting;

public class SpawnManager : MonoBehaviour
{
    public GameObject ship;

    public Camera headCamera;

    public GameManager gameManager;

    public float loseTime;

    private MRUKRoom room;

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
        
    }
}
