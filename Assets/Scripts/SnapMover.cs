using UnityEngine;

public class SnapMover : MonoBehaviour
{
    public Transform player;

    public GameObject snaps;

    public float waistOffset;

    void LateUpdate()
    {
        snaps.transform.position = player.position - new Vector3(0, waistOffset, 0);
        Vector3 flatForward = Vector3.ProjectOnPlane(player.forward, Vector3.up);
        if (flatForward.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(flatForward, Vector3.up);
            snaps.transform.rotation = Quaternion.Slerp(snaps.transform.rotation, targetRot, Time.deltaTime * 5f);
        }
    }
}
