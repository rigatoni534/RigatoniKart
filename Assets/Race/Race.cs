using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Runs the race: countdown, checkpoints, laps, timer, finish and restart. RaceUI.cs shows it on screen.
// Restart with Menu on the controller or Enter. B or Tab opens the main menu, except in the middle of a race.
// Untick the Race object to drive freely.
public class Race : MonoBehaviour
{
    public enum Phase { Countdown, Racing, Finished }

    public KartController kart;
    public int laps = 3;
    public float countdownSeconds = 3f;

    [Header("Track")]
    [Tooltip("Checkpoints in driving order. The first is the finish line.")]
    public Transform[] gates;
    public float gateHalfWidth = 9f;

    public Phase State { get; private set; }
    public int Lap { get; private set; }
    public float RaceTime { get; private set; }
    public float CountdownLeft { get; private set; }
    public bool MissedCheckpoint { get; private set; }
    public bool WrongWay => wrongWayTime > 0.7f;
    public IReadOnlyList<float> LapTimes => lapTimes;

    readonly List<float> lapTimes = new List<float>();
    Rigidbody body;
    CinemachineVirtualCamera rig;
    Vector3 gridPosition;
    Quaternion gridRotation;
    Vector3 lastPosition;
    int nextGate;
    float lapStart;
    float wrongWayTime;

    void Start()
    {
        body = kart.GetComponent<Rigidbody>();
        rig = FindObjectOfType<CinemachineVirtualCamera>();
        gridPosition = kart.transform.position;
        gridRotation = kart.transform.rotation;
        Restart();
    }

    void OnDisable()
    {
        if (kart != null) kart.Locked = false;
    }

    public void Restart()
    {
        kart.SetRespawn(gridPosition, gridRotation);
        kart.ResetKart();
        kart.Locked = true;

        State = Phase.Countdown;
        CountdownLeft = countdownSeconds;
        Lap = 1;
        RaceTime = 0f;
        lapStart = 0f;
        lapTimes.Clear();
        nextGate = 1; // The kart starts just behind the finish line.
        MissedCheckpoint = false;
        wrongWayTime = 0f;
        lastPosition = gridPosition;
        if (rig != null) rig.PreviousStateIsValid = false;
    }

    void Update()
    {
        if (State != Phase.Racing && MenuPressed())
        {
            SceneLoader.Load("MainMenu");
            return;
        }

        bool restart = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
        foreach (Gamepad pad in Gamepad.all) restart |= pad.startButton.wasPressedThisFrame;
        if (restart) Restart();

        if (State != Phase.Countdown) return;
        CountdownLeft -= Time.deltaTime;
        if (CountdownLeft > 0f) return;
        State = Phase.Racing;
        kart.Locked = false;
    }

    static bool MenuPressed()
    {
        bool pressed = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        foreach (Gamepad pad in Gamepad.all) pressed |= pad.buttonEast.wasPressedThisFrame;
        return pressed;
    }

    void FixedUpdate()
    {
        if (State != Phase.Racing) return;
        RaceTime += Time.fixedDeltaTime;

        Vector3 from = lastPosition;
        Vector3 to = body.position;
        lastPosition = to;

        // A big jump in one step means the kart was put back on the track.
        if ((to - from).sqrMagnitude > 9f)
        {
            MissedCheckpoint = false;
            wrongWayTime = 0f;
            if (rig != null) rig.PreviousStateIsValid = false;
            return;
        }

        if (Crossed(gates[nextGate], from, to))
        {
            PassGate();
            return;
        }

        for (int ahead = 1; ahead <= 3; ahead++)
        {
            if (Crossed(gates[(nextGate + ahead) % gates.Length], from, to)) MissedCheckpoint = true;
        }

        Vector3 trackDirection = LastGate.forward + gates[nextGate].forward;
        bool wrongWay = Vector3.Dot(body.velocity, trackDirection.normalized) < -3f;
        wrongWayTime = wrongWay ? wrongWayTime + Time.fixedDeltaTime : 0f;
    }

    // How far round the current lap the kart is, from 0 to 1.
    public float LapProgress
    {
        get
        {
            if (body == null) return 0f;
            int passed = (nextGate + gates.Length - 1) % gates.Length;
            Vector3 gap = gates[nextGate].position - LastGate.position;
            float between = Mathf.Clamp01(Vector3.Dot(body.position - LastGate.position, gap) / gap.sqrMagnitude);
            return (passed + between) / gates.Length;
        }
    }

    Transform LastGate => gates[(nextGate + gates.Length - 1) % gates.Length];

    bool Crossed(Transform gate, Vector3 from, Vector3 to)
    {
        Vector3 before = gate.InverseTransformPoint(from);
        Vector3 after = gate.InverseTransformPoint(to);
        return before.z < 0f && after.z >= 0f && Mathf.Abs(after.x) <= gateHalfWidth && Mathf.Abs(after.y) <= 12f;
    }

    void PassGate()
    {
        Transform gate = gates[nextGate];
        kart.SetRespawn(gate.position, gate.rotation);
        MissedCheckpoint = false;

        bool lapDone = nextGate == 0;
        nextGate = (nextGate + 1) % gates.Length;
        if (!lapDone) return;

        lapTimes.Add(RaceTime - lapStart);
        lapStart = RaceTime;
        if (lapTimes.Count == laps)
        {
            State = Phase.Finished;
            kart.Locked = true;
            return;
        }

        Lap++;
    }
}
