using UnityEngine;

public class GameManager : MonoBehaviour
{
    public int numShips;

    public float spawnDelay;

    public SpawnManager spawnManager;

    public GameObject startUI;

    public GameObject winUI;

    public GameObject loseUI;

    public int spawnType;

    public bool hidePokeDots = true;

    private float spawnTimer = 0;

    private bool started = false;

    private int remainingShips;

    private int shipsToSpawn;

    void Start()
    {
        if (hidePokeDots)
        {
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name == "PokeLocation")
                {
                    MeshRenderer mr = t.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.enabled = false;
                    }
                }
            }
        }
    }

    void Update()
    {
        if (started)
        {
            if (spawnTimer <= 0 && shipsToSpawn > 0)
            {
                if (spawnType == 0)
                {
                    spawnManager.SpawnArmLength();
                }
                else if (spawnType == 1)
                {
                    spawnManager.SpawnInRoom();
                }
                else if (spawnType == 2)
                {
                    spawnManager.SpawnOutOfRoom();
                }

                spawnTimer = spawnDelay;
                shipsToSpawn--;
            }

            spawnTimer -= Time.deltaTime;

            if (remainingShips == 0)
            {
                EndGame();
                winUI.SetActive(true);
            }
        }
    }

    public bool IsGameOver()
    {
        return !started;
    }

    public void LevelLost()
    {
        if (started) {
            EndGame();
            loseUI.SetActive(true);
        }
    }

    public void ShipDestroyed()
    {
        if (started) {
            remainingShips--;
        }
    }

    public void StartGame()
    {
        startUI.SetActive(false);
        started = true;
        remainingShips = numShips;
        shipsToSpawn = numShips;
    }

    private void EndGame()
    {
        started = false;
        remainingShips = 0;
        spawnTimer = 0;
        shipsToSpawn = 0;
    }
}
