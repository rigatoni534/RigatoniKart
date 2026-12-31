using UnityEngine;

// A trigger that does something to karts that touch it.
[RequireComponent(typeof(Collider))]
public class TrackZone : MonoBehaviour
{
    public enum Effect { Glide, Boost, BackToCheckpoint }

    public Effect effect;
    public float boostSeconds = 0.8f;

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody == null) return;
        var kart = other.attachedRigidbody.GetComponent<KartController>();
        if (kart == null) return;

        if (effect == Effect.Glide) kart.StartGlide();
        else if (effect == Effect.Boost) kart.Boost(boostSeconds);
        else kart.ResetKart();
    }
}
