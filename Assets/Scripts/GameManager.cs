using UnityEngine;

public class GameManager : MonoBehaviour
{
    public int numShips;

    public float spawnDelay;

    public SpawnManager spawnManager;

    public GameObject test;

    public GameObject testWin;

    public GameObject testLose;

    public int spawnType;

    private float spawnTimer = 0;

    private bool started = false;

    private int remainingShips;

    void Update()
    {
        if (started)
        {
            if (spawnTimer <= 0 && remainingShips > 0)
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
            }

            spawnTimer -= Time.deltaTime;

            if (remainingShips == 0)
            {
                EndGame();
                test.SetActive(false);
                testWin.SetActive(true);
            }
        }
    }

    public void LevelLost()
    {
        if (started) {
            EndGame();
            test.SetActive(false);
            testLose.SetActive(true);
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
        started = true;
        remainingShips = numShips;
    }

    private void EndGame()
    {
        started = false;
        remainingShips = 0;
        spawnTimer = 0;
    }
}
