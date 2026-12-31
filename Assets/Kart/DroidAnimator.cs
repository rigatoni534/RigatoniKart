using UnityEngine;

// Moves Droid. He stands on his legs while waiting; to drive, each leg turns sideways and becomes a wheel.
[DefaultExecutionOrder(50)] // After KartController has rolled the wheels.
public class DroidAnimator : MonoBehaviour
{
    public KartController kart;
    public Transform upper;
    public Transform torso;
    public Transform head;
    [Header("Left, then right")]
    public Transform[] arms;
    public Transform[] wheels;
    public Transform[] rolls;
    public Transform[] legs;
    public Transform[] tyres;

    public float wheelRadius = 0.27f;
    public float wheelOffset = 0.27f;
    public float legHeight = 0.11f;
    public float legOffset = 0.144f;
    public float bodyRise = 0.27f;
    public float standAfter = 1.5f;

    // 0 = standing on legs, 1 = on wheels.
    public float Wheels { get; private set; }

    Race race;
    M3Spring change;
    float stillTime;
    float lean;
    float turn;
    float speedPose;
    float glidePose;
    float cheerPose;

    void Start()
    {
        race = FindObjectOfType<Race>();
    }

    void OnEnable()
    {
        change = new M3Spring(0f);
        stillTime = standAfter;
    }

    void LateUpdate()
    {
        float speed = kart.Speed;
        bool still = Mathf.Abs(speed) < 0.6f && Mathf.Abs(kart.Drive) < 0.05f && kart.IsGrounded && !kart.InAntigravity;
        stillTime = still ? stillTime + Time.deltaTime : 0f;
        bool standing = still && (kart.Locked || stillTime > standAfter);
        Wheels = Mathf.Clamp(change.Step(standing ? 0f : 1f, 170f, 0.62f), 0f, 1.15f);
        float fold = Mathf.Clamp01(Wheels);

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            wheels[i].localPosition = new Vector3(
                side * Mathf.Lerp(legOffset, wheelOffset, fold), Mathf.Lerp(legHeight, wheelRadius, fold), 0f);
            rolls[i].localRotation = Quaternion.Slerp(Quaternion.identity, rolls[i].localRotation, fold);
            legs[i].localRotation = Quaternion.Euler(0f, 0f, side * 90f * fold);
            legs[i].localScale = new Vector3(Mathf.Lerp(1f, 1.3f, fold), Mathf.Lerp(1f, 0.56f, fold), Mathf.Lerp(1f, 1.3f, fold));
            float tyre = Mathf.Clamp01((Wheels - 0.35f) / 0.65f);
            tyres[i].gameObject.SetActive(tyre > 0.01f);
            tyres[i].localScale = Vector3.one * Mathf.Max(tyre, 0.01f);
        }
        upper.localPosition = Vector3.up * (bodyRise * Wheels);

        // Leans into the throttle like a self-balancing scooter.
        float ease = 1f - Mathf.Exp(-9f * Time.deltaTime);
        bool cheering = race != null && race.State == Race.Phase.Finished;
        lean = Mathf.Lerp(lean, fold * (kart.Drive * 13f + (kart.IsBoosting ? 9f : 0f)), ease);
        turn = Mathf.Lerp(turn, kart.Steering, ease);
        speedPose = Mathf.Lerp(speedPose, Mathf.Clamp01(Mathf.Abs(speed) / kart.maxSpeed) * fold, ease);
        glidePose = Mathf.Lerp(glidePose, kart.IsGliding ? 1f : 0f, ease);
        cheerPose = Mathf.Lerp(cheerPose, standing ? 1f : 0f, ease);

        float time = Time.time;
        torso.localRotation = Quaternion.Euler(lean, 0f, 0f);
        float look = cheerPose * Mathf.Sin(time * 1.3f) * 10f;
        head.localRotation = Quaternion.Euler(-lean * 0.3f, turn * 28f + look, cheerPose * Mathf.Sin(time * 2.1f) * 5f);

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            float back = speedPose * (38f + Mathf.Sin(time * 17f + i) * 2f);
            float outward = 4f + speedPose * 10f + Mathf.Max(0f, -turn * side) * 38f;
            if (cheering) outward = Mathf.Lerp(outward, 150f + Mathf.Sin(time * 11f + i * 2f) * 16f, cheerPose);
            else if (i == 1) outward = Mathf.Lerp(outward, 138f + Mathf.Sin(time * 8f) * 20f, cheerPose); // Waves hello.
            back = Mathf.Lerp(back, 0f, Mathf.Max(glidePose, cheerPose));
            outward = Mathf.Lerp(outward, 158f, glidePose); // Holds on to the glider.
            arms[i].localRotation = Quaternion.Euler(back, 0f, side * outward);
        }
    }
}
