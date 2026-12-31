using UnityEngine;
using UnityEngine.InputSystem;

// Drives the kart.
// Controller: right trigger = gas, left trigger = brake/reverse, left stick = steer, Y = reset.
// Keyboard: W/S or up/down, A/D or left/right, R = reset.
[RequireComponent(typeof(Rigidbody))]
public class KartController : MonoBehaviour
{
    [Header("Speed (metres per second)")]
    public float maxSpeed = 18f;
    public float maxReverseSpeed = 7f;
    public float acceleration = 12f;
    public float brakePower = 30f;
    public float coastSlowdown = 6f;

    [Header("Steering")]
    public float turnSpeed = 120f;
    [Range(0f, 1f)] public float topSpeedSteering = 0.6f;
    public float sideGrip = 8f;

    [Header("Visuals")]
    public Transform[] steeringWheels;
    public Transform[] rollingWheels;
    public Transform bean;
    public float wheelRadius = 0.25f;
    public float maxWheelAngle = 25f;
    public float beanLean = 15f;

    const float GroundedGrace = 0.1f;

    Rigidbody body;
    Vector3 startPosition;
    Quaternion startRotation;
    Vector3 groundNormal = Vector3.up;
    float lastGroundedTime = -1f;

    float gas;
    float brake;
    float steer;
    float smoothSteer;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = new Vector3(0f, 0.15f, 0f);
        body.sleepThreshold = 0f; // Ground contact is only reported while awake.
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    void Update()
    {
        ReadInput();
        AnimateVisuals();

        if (transform.position.y < -10f)
        {
            ResetKart();
        }
    }

    void ReadInput()
    {
        gas = 0f;
        brake = 0f;
        steer = 0f;
        bool reset = false;

        // Listen to every connected controller and use the strongest input.
        foreach (Gamepad pad in Gamepad.all)
        {
            // Both triggers read 0 to 1, so a half pull gives half the power.
            gas = Mathf.Max(gas, pad.rightTrigger.ReadValue());
            brake = Mathf.Max(brake, pad.leftTrigger.ReadValue());
            float stick = pad.leftStick.x.ReadValue();
            if (Mathf.Abs(stick) > Mathf.Abs(steer)) steer = stick;
            reset |= pad.buttonNorth.wasPressedThisFrame;
        }

        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) gas = 1f;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) brake = 1f;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) steer -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) steer += 1f;
            reset |= keys.rKey.wasPressedThisFrame;
        }

        steer = Mathf.Clamp(steer, -1f, 1f);

        if (reset)
        {
            ResetKart();
        }
    }

    void FixedUpdate()
    {
        if (Time.time - lastGroundedTime > GroundedGrace)
        {
            return; // In the air: let physics carry the kart.
        }

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, groundNormal).normalized;
        Vector3 right = Vector3.Cross(groundNormal, forward);
        Vector3 velocity = body.velocity;

        float speed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);
        float upSpeed = Vector3.Dot(velocity, groundNormal);

        speed = NextSpeed(speed);
        sideSpeed *= Mathf.Exp(-sideGrip * Time.fixedDeltaTime);
        body.velocity = forward * speed + right * sideSpeed + groundNormal * upSpeed;

        // No turning on the spot, and steering flips when reversing, like a real kart.
        float rolling = Mathf.Clamp(speed / 4f, -1f, 1f);
        float highSpeed = Mathf.Lerp(1f, topSpeedSteering, Mathf.Abs(speed) / maxSpeed);
        float yaw = steer * turnSpeed * Mathf.Deg2Rad * rolling * highSpeed;
        Vector3 spin = Vector3.ProjectOnPlane(body.angularVelocity, transform.up);
        body.angularVelocity = spin + transform.up * yaw;
    }

    float NextSpeed(float speed)
    {
        float drive = gas - brake;
        float target = 0f;
        float rate = coastSlowdown;

        if (drive > 0.01f)
        {
            target = maxSpeed * drive;
            if (speed < 0f) rate = brakePower;
            else if (speed < target) rate = acceleration;
        }
        else if (drive < -0.01f)
        {
            if (speed > 0.5f)
            {
                rate = Mathf.Max(coastSlowdown, brakePower * -drive);
            }
            else
            {
                target = maxReverseSpeed * drive;
                rate = acceleration;
            }
        }

        return Mathf.MoveTowards(speed, target, rate * Time.fixedDeltaTime);
    }

    void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            // Flat enough to drive on, and touching the underside of the kart.
            if (normal.y > 0.6f && Vector3.Dot(normal, transform.up) > 0.5f)
            {
                groundNormal = normal;
                lastGroundedTime = Time.time;
                return;
            }
        }
    }

    void ResetKart()
    {
        body.velocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = startPosition;
        body.rotation = startRotation;
        transform.SetPositionAndRotation(startPosition, startRotation);
    }

    void AnimateVisuals()
    {
        smoothSteer = Mathf.Lerp(smoothSteer, steer, 1f - Mathf.Exp(-12f * Time.deltaTime));

        foreach (Transform wheel in steeringWheels)
        {
            wheel.localRotation = Quaternion.Euler(0f, smoothSteer * maxWheelAngle, 0f);
        }

        float speed = Vector3.Dot(body.velocity, transform.forward);
        float roll = speed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime;
        foreach (Transform wheel in rollingWheels)
        {
            wheel.Rotate(roll, 0f, 0f, Space.Self);
        }

        bean.localRotation = Quaternion.Euler((brake - gas) * 6f, 0f, -smoothSteer * beanLean);
    }
}
