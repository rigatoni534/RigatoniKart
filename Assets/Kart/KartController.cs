using UnityEngine;
using UnityEngine.InputSystem;

// Drives the kart.
// Controller: right trigger = gas, left trigger = brake/reverse, left stick = steer,
//             hold RB while steering = drift, Y = reset.
// Keyboard: W/S or up/down, A/D or left/right, Space = drift, R = reset.
[RequireComponent(typeof(Rigidbody))]
public class KartController : MonoBehaviour
{
    [Header("Speed (metres per second)")]
    public float maxSpeed = 18f;
    public float maxReverseSpeed = 7f;
    public float acceleration = 12f;
    public float brakePower = 30f;
    public float coastSlowdown = 6f;

    [Header("Steering (degrees per second)")]
    public float turnSpeed = 145f;
    [Range(0f, 1f)] public float topSpeedSteering = 0.65f;
    public float airTurnSpeed = 60f;
    public float airLevelling = 5f;
    public float sideGrip = 14f;

    [Header("Drift")]
    public float minDriftSpeed = 8f;
    public float driftTurnWide = 40f;
    public float driftTurnTight = 135f;
    public float driftGrip = 9f;

    [Header("Drift boost (one entry per spark colour)")]
    public float[] boostChargeTimes = { 0.8f, 1.8f, 3f };
    public float[] boostDurations = { 0.6f, 1.1f, 1.8f };
    public float boostSpeed = 25f;
    public float boostAcceleration = 45f;

    [Header("Visuals")]
    public Transform visuals;
    public Transform[] steeringWheels;
    public Transform[] rollingWheels;
    public Transform driver;
    public Transform handWheel;
    public float wheelRadius = 0.25f;
    public float maxWheelAngle = 25f;
    public float driverLean = 15f;
    public float handWheelTurn = 80f;
    public float driftAngle = 18f;
    public float hopHeight = 0.25f;

    const float GroundedGrace = 0.1f;
    const float HopTime = 0.25f;

    // For effects: 0 = not charged yet, then 1 to 3.
    public int DriftLevel { get; private set; }
    public bool IsDrifting => driftDirection != 0f;
    public bool IsBoosting => boostTimeLeft > 0f;
    public bool IsGrounded => Time.time - lastGroundedTime <= GroundedGrace;

    Rigidbody body;
    Vector3 startPosition;
    Quaternion startRotation;
    Vector3 groundNormal = Vector3.up;
    float lastGroundedTime = -1f;

    float gas;
    float brake;
    float steer;
    bool driftHeld;

    float turnInput;
    float driftDirection; // -1 = left, 1 = right, 0 = not drifting
    float driftCharge;
    float boostTimeLeft;
    float hopTimeLeft;

    float smoothSteer;
    float smoothDrift;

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
        bool drift = false;
        bool reset = false;

        // Listen to every connected controller and use the strongest input.
        foreach (Gamepad pad in Gamepad.all)
        {
            // Both triggers read 0 to 1, so a half pull gives half the power.
            gas = Mathf.Max(gas, pad.rightTrigger.ReadValue());
            brake = Mathf.Max(brake, pad.leftTrigger.ReadValue());
            float stick = pad.leftStick.x.ReadValue();
            if (Mathf.Abs(stick) > Mathf.Abs(steer)) steer = stick;
            drift |= pad.rightShoulder.isPressed;
            reset |= pad.buttonNorth.wasPressedThisFrame;
        }

        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) gas = 1f;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) brake = 1f;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) steer -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) steer += 1f;
            drift |= keys.spaceKey.isPressed;
            reset |= keys.rKey.wasPressedThisFrame;
        }

        steer = Mathf.Clamp(steer, -1f, 1f);

        if (drift && !driftHeld && IsGrounded)
        {
            hopTimeLeft = HopTime;
        }
        driftHeld = drift;

        if (reset)
        {
            ResetKart();
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        turnInput = Mathf.MoveTowards(turnInput, steer, 8f * dt);
        boostTimeLeft = Mathf.Max(0f, boostTimeLeft - dt);

        if (!IsGrounded)
        {
            // In the air: physics carries the kart, with a little steering.
            if (!driftHeld) EndDrift(true);
            SetTurn(turnInput * airTurnSpeed);
            LevelOut(dt);
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, groundNormal).normalized;
        Vector3 right = Vector3.Cross(groundNormal, forward);
        Vector3 velocity = body.velocity;

        float speed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);
        float upSpeed = Vector3.Dot(velocity, groundNormal);

        UpdateDrift(speed, dt);

        // Tyre grip turns sideways sliding back into forward speed, so corners don't slow you down.
        float gripped = sideSpeed * Mathf.Exp(-(IsDrifting ? driftGrip : sideGrip) * dt);
        if (speed > Mathf.Abs(sideSpeed))
        {
            speed = Mathf.Sqrt(speed * speed + sideSpeed * sideSpeed - gripped * gripped);
        }

        speed = NextSpeed(speed, dt);
        body.velocity = forward * speed + right * gripped + groundNormal * upSpeed;
        SetTurn(TurnRate(speed));
    }

    float TurnRate(float speed)
    {
        if (IsDrifting)
        {
            // Stick into the slide tightens it, stick away widens it.
            float into = (turnInput * driftDirection + 1f) / 2f;
            return driftDirection * Mathf.Lerp(driftTurnWide, driftTurnTight, into);
        }

        // No turning on the spot, and steering flips when reversing, like a real kart.
        float rolling = Mathf.Clamp(speed / 4f, -1f, 1f);
        float highSpeed = Mathf.Lerp(1f, topSpeedSteering, Mathf.Abs(speed) / maxSpeed);
        return turnInput * turnSpeed * rolling * highSpeed;
    }

    void SetTurn(float degreesPerSecond)
    {
        Vector3 tilt = Vector3.ProjectOnPlane(body.angularVelocity, transform.up);
        body.angularVelocity = tilt + transform.up * (degreesPerSecond * Mathf.Deg2Rad);
    }

    // Turns the wheels back towards the ground, so jumps land well and a flipped kart rights itself.
    void LevelOut(float dt)
    {
        Vector3 up = transform.up;
        Vector3 axis = Vector3.Cross(up, Vector3.up);
        if (up.y < 0f)
        {
            // Past sideways: keep full strength, and pick a side when exactly upside down.
            axis = axis.sqrMagnitude > 0.0001f ? axis.normalized : transform.forward;
        }

        Vector3 turn = Vector3.Project(body.angularVelocity, up);
        Vector3 tilt = body.angularVelocity - turn;
        body.angularVelocity = turn + Vector3.Lerp(tilt, axis * airLevelling, 1f - Mathf.Exp(-8f * dt));
    }

    void UpdateDrift(float speed, float dt)
    {
        if (!IsDrifting)
        {
            if (driftHeld && speed > minDriftSpeed && Mathf.Abs(steer) > 0.3f)
            {
                driftDirection = Mathf.Sign(steer);
                driftCharge = 0f;
                DriftLevel = 0;
            }
            return;
        }

        if (speed < minDriftSpeed * 0.6f)
        {
            EndDrift(false); // Hit something or braked: the charge is lost.
            return;
        }

        if (!driftHeld)
        {
            EndDrift(true);
            return;
        }

        // Tight drifts charge faster than lazy ones.
        float into = (turnInput * driftDirection + 1f) / 2f;
        driftCharge += dt * Mathf.Lerp(0.5f, 1.2f, into);

        DriftLevel = 0;
        while (DriftLevel < boostChargeTimes.Length && driftCharge >= boostChargeTimes[DriftLevel])
        {
            DriftLevel++;
        }
    }

    void EndDrift(bool withBoost)
    {
        if (withBoost && IsDrifting && DriftLevel > 0)
        {
            boostTimeLeft = Mathf.Max(boostTimeLeft, boostDurations[DriftLevel - 1]);
        }
        driftDirection = 0f;
        driftCharge = 0f;
        DriftLevel = 0;
    }

    float NextSpeed(float speed, float dt)
    {
        float drive = gas - brake;
        float target = 0f;
        float rate = coastSlowdown;

        if (IsBoosting && brake < 0.1f)
        {
            target = boostSpeed;
            rate = boostAcceleration;
        }
        else if (drive > 0.01f)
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

        return Mathf.MoveTowards(speed, target, rate * dt);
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
        EndDrift(false);
        boostTimeLeft = 0f;
        turnInput = 0f;
        body.velocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = startPosition;
        body.rotation = startRotation;
        transform.SetPositionAndRotation(startPosition, startRotation);
    }

    void AnimateVisuals()
    {
        float ease = 1f - Mathf.Exp(-12f * Time.deltaTime);
        smoothSteer = Mathf.Lerp(smoothSteer, steer, ease);
        smoothDrift = Mathf.Lerp(smoothDrift, driftDirection, ease);

        // Drifting points the kart into the corner; the hop is a quick little arc.
        hopTimeLeft = Mathf.Max(0f, hopTimeLeft - Time.deltaTime);
        float hop = Mathf.Sin(hopTimeLeft / HopTime * Mathf.PI) * hopHeight;
        visuals.localPosition = new Vector3(0f, hop, 0f);
        visuals.localRotation = Quaternion.Euler(0f, smoothDrift * driftAngle, 0f);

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

        float lean = Mathf.Clamp(smoothSteer + smoothDrift, -1.5f, 1.5f);
        driver.localRotation = Quaternion.Euler((brake - gas) * 6f, 0f, -lean * driverLean);
        handWheel.localRotation = Quaternion.Euler(0f, 0f, smoothSteer * handWheelTurn);
    }
}
