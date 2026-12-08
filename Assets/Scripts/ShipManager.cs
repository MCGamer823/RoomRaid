
using System;
using UnityEngine;

public class ShipManager : MonoBehaviour
{   
    public AudioSource popSound;

    public GameObject ship;

    public ParticleSystem popEffect;

    public AudioSource ticking;

    public GameObject balloon;
    
    public GameObject shipVisuals;

    private float loseTime;

    private float lifetime = 0;

    private bool popped = false;

    private GameManager gameManager;

    void Update()
    {
        if (!popped)
        {
            lifetime += Time.deltaTime;
            if (loseTime - lifetime <= 5.0f && !gameManager.IsGameOver() && !ticking.isPlaying)
            {
                ticking.Play();
            }
            if (lifetime >= loseTime)
            {
                ticking.Stop();
                gameManager.LevelLost();
            }
        }
    }

    public void passThrough(float lTime, GameManager gm)
    {
        loseTime = lTime;
        gameManager = gm;
    }

    public void OnTriggerEnter(Collider other)
    {
        popped = true;
        lifetime = 0;
        gameManager.ShipDestroyed();
        Destroy(balloon);
        shipVisuals.GetComponent<Rigidbody>().useGravity = true;
        ship.GetComponent<SphereCollider>().enabled = false;
        popSound.time = 0.25f;
        popSound.Play();
        popEffect.Play();
        Destroy(ship, 0.5f);
    }
}
