using UnityEngine;

public class LaserManager : MonoBehaviour
{
    public float lifetime = 10f;

    public GameObject laser;

    public bool canBreakMesh = false;

    void Start()
    {
        Destroy(laser, lifetime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.tag != "antilaser") {
            Destroy(laser);
        }
    }

    public bool CanBreakMesh()
    {
        return canBreakMesh;
    }
}
