using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Right stick moves the camera around the kart. Hold the right stick in to look behind.
// Keyboard: hold C to look behind.
public class KartCamera : MonoBehaviour
{
    [Tooltip("Found automatically when left empty.")]
    public CinemachineVirtualCamera rig;

    [Tooltip("How slowly the camera swings round behind the kart in corners.")]
    public float followLag = 0.4f;
    public float turnSpeed = 200f;
    public float tiltSpeed = 90f;
    public float lowestTilt = -20f;
    public float highestTilt = 40f;
    public float returnDelay = 0.6f;
    public float returnTime = 0.25f;

    CinemachineTransposer follow;
    KartController kart;
    Transform cameraUp;
    Vector3 normalOffset;
    float yaw;
    float tilt;
    float yawVelocity;
    float tiltVelocity;
    float idleTime;
    bool lookingBack;

    void Start()
    {
        if (rig == null) rig = FindObjectOfType<CinemachineVirtualCamera>();
        if (rig != null) follow = rig.GetCinemachineComponent<CinemachineTransposer>();
        if (follow == null)
        {
            enabled = false;
            return;
        }
        follow.m_YawDamping = followLag;
        normalOffset = follow.m_FollowOffset;

        // On antigravity roads the camera rolls over with the kart.
        kart = GetComponent<KartController>();
        cameraUp = new GameObject("Camera Up").transform;
        var brain = FindObjectOfType<CinemachineBrain>();
        if (brain != null) brain.m_WorldUpOverride = cameraUp;
    }

    void Update()
    {
        Vector3 up = Vector3.Slerp(cameraUp.up, kart.Up, 1f - Mathf.Exp(-9f * Time.deltaTime));
        cameraUp.rotation = Quaternion.FromToRotation(cameraUp.up, up) * cameraUp.rotation;

        Vector2 stick = Vector2.zero;
        bool lookBack = Keyboard.current != null && Keyboard.current.cKey.isPressed;
        foreach (Gamepad pad in Gamepad.all)
        {
            Vector2 value = pad.rightStick.ReadValue();
            if (value.sqrMagnitude > stick.sqrMagnitude) stick = value;
            lookBack |= pad.rightStickButton.isPressed;
        }

        // Pressing the stick in usually nudges it, so ignore its direction while held.
        if (lookBack) stick = Vector2.zero;

        if (stick.sqrMagnitude > 0.01f)
        {
            yaw = Mathf.DeltaAngle(0f, yaw + stick.x * turnSpeed * Time.deltaTime);
            tilt = Mathf.Clamp(tilt - stick.y * tiltSpeed * Time.deltaTime, lowestTilt, highestTilt);
            yawVelocity = 0f;
            tiltVelocity = 0f;
            idleTime = 0f;
        }
        else
        {
            idleTime += Time.deltaTime;
            if (idleTime > returnDelay)
            {
                yaw = Mathf.SmoothDamp(yaw, 0f, ref yawVelocity, returnTime);
                tilt = Mathf.SmoothDamp(tilt, 0f, ref tiltVelocity, returnTime);
            }
        }

        follow.m_FollowOffset = lookBack
            ? Quaternion.Euler(0f, 180f, 0f) * normalOffset
            : Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f) * normalOffset;

        if (lookBack != lookingBack)
        {
            lookingBack = lookBack;
            rig.PreviousStateIsValid = false; // Cut straight to the new view instead of swinging.
        }
    }
}
