using UnityEngine;

// Stretches the driver's arms from the shoulders to the hands on the steering wheel.
public class DriverArms : MonoBehaviour
{
    public Transform[] shoulders;
    public Transform[] hands;
    public Transform[] arms;

    void LateUpdate()
    {
        Pose();
    }

    public void Pose()
    {
        for (int i = 0; i < arms.Length; i++)
        {
            Vector3 reach = hands[i].position - shoulders[i].position;
            arms[i].SetPositionAndRotation(shoulders[i].position, Quaternion.LookRotation(reach, transform.up));
            arms[i].localScale = new Vector3(1f, 1f, reach.magnitude); // The arm model is one metre long.
        }
    }
}
