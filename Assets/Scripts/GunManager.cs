using Oculus.Interaction;
using Oculus.Interaction.Input;
using Oculus.Interaction.PoseDetection;
using Unity.VisualScripting;
using UnityEngine;

public class GunManager : MonoBehaviour
{
    public GameObject laser;

    public Transform firePoint;

    public DistanceGrabInteractable gun;

    public float fireRate;

    private Handedness hand;

    private OVRInput.Controller controller;

    private float cooldown;

    // Update is called once per frame
    void Update()
    {
        if (gun.State == InteractableState.Select) {
            foreach (var interactor in gun.SelectingInteractors)
            {
                IController ctrl = interactor.GetComponentInParent<IController>();
                if (ctrl != null)
                {
                    hand = ctrl.Handedness;
                }
            }
            if (hand == Handedness.Left)
            {
                controller = OVRInput.Controller.LTouch;
            } else if (hand == Handedness.Right)
            {
                controller = OVRInput.Controller.RTouch;
            }
            if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, controller) && cooldown <= 0)
            {
                cooldown = fireRate;
                GameObject spawnedLaser = Instantiate(laser, firePoint.position, firePoint.rotation * laser.transform.rotation);
                spawnedLaser.GetComponent<Rigidbody>().linearVelocity = firePoint.forward * 10f;
                gameObject.GetComponent<AudioSource>().Play();
            }
        }
        if (cooldown > 0)
        {
            cooldown -= Time.deltaTime;
        }
    }
}
