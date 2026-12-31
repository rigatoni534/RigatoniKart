using System;
using UnityEngine;

// The racers to choose from. Choosing one swaps the model and how the kart drives.
public class KartCharacters : MonoBehaviour
{
    [Serializable]
    public class Racer
    {
        public string name;
        public string tagline;

        [Header("Driving")]
        public float maxSpeed = 18f;
        public float acceleration = 12f;
        public float boostSpeed = 25f;
        public float turnSpeed = 145f;
        public float driftTurnWide = 40f;
        public float driftTurnTight = 135f;

        [Header("Model")]
        public GameObject[] parts;
        public Transform driver;
        public Transform handWheel;
        public Transform[] steeringWheels;
        public Transform[] rollingWheels;
        public float wheelRadius = 0.25f;

        [Header("Where the effects sit")]
        public Vector3 flameSpot;
        public Vector3[] sparkSpots;
        public Vector3[] glowSpots;
    }

    const string Setting = "Racer";

    public KartController kart;
    public KartEffects effects;
    public Racer[] racers;

    public int Chosen { get; private set; }
    public Racer Current => racers[Chosen];

    void Awake()
    {
        Choose(PlayerPrefs.GetInt(Setting, 0));
    }

    public void Choose(int index)
    {
        Chosen = (index % racers.Length + racers.Length) % racers.Length;
        PlayerPrefs.SetInt(Setting, Chosen);
        for (int i = 0; i < racers.Length; i++)
        {
            foreach (GameObject part in racers[i].parts) part.SetActive(i == Chosen);
        }

        Racer racer = Current;
        kart.maxSpeed = racer.maxSpeed;
        kart.acceleration = racer.acceleration;
        kart.boostSpeed = racer.boostSpeed;
        kart.turnSpeed = racer.turnSpeed;
        kart.driftTurnWide = racer.driftTurnWide;
        kart.driftTurnTight = racer.driftTurnTight;
        kart.driver = racer.driver;
        kart.handWheel = racer.handWheel;
        kart.steeringWheels = racer.steeringWheels;
        kart.rollingWheels = racer.rollingWheels;
        kart.wheelRadius = racer.wheelRadius;

        effects.boostFlame.transform.localPosition = racer.flameSpot;
        for (int i = 0; i < effects.driftSparks.Length; i++) effects.driftSparks[i].transform.localPosition = racer.sparkSpots[i];
        for (int i = 0; i < effects.hoverGlows.Length; i++) effects.hoverGlows[i].localPosition = racer.glowSpots[i];
    }
}
