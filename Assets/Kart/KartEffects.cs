using UnityEngine;

// Drift sparks, boost flames, the glider and the antigravity glow. The spark colour shows how big the boost will be.
public class KartEffects : MonoBehaviour
{
    public KartController kart;
    public ParticleSystem[] driftSparks;
    public ParticleSystem boostFlame;
    public Transform glider;
    public Transform[] hoverGlows;

    [Header("Not charged yet, then boost 1, 2 and 3")]
    public Color[] sparkColors =
    {
        new Color(0.8f, 0.8f, 0.8f),
        new Color(0.2f, 0.6f, 1f),
        new Color(1f, 0.5f, 0.05f),
        new Color(1f, 0.2f, 0.75f)
    };

    float gliderSize;
    float glowSize;

    void Update()
    {
        int level = Mathf.Min(kart.DriftLevel, sparkColors.Length - 1);
        foreach (ParticleSystem sparks in driftSparks)
        {
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.enabled = kart.IsDrifting && kart.IsGrounded;
            emission.rateOverTime = level == 0 ? 40f : 150f;

            ParticleSystem.MainModule main = sparks.main;
            main.startColor = sparkColors[level];
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.13f + 0.03f * level);
        }

        ParticleSystem.EmissionModule flame = boostFlame.emission;
        flame.enabled = kart.IsBoosting;

        float ease = 1f - Mathf.Exp(-10f * Time.deltaTime);
        gliderSize = Mathf.Lerp(gliderSize, kart.IsGliding ? 1f : 0f, ease);
        glowSize = Mathf.Lerp(glowSize, kart.InAntigravity ? 1f : 0f, ease);
        if (glider != null) Show(glider, gliderSize);
        foreach (Transform glow in hoverGlows) Show(glow, glowSize);
    }

    static void Show(Transform part, float size)
    {
        part.gameObject.SetActive(size > 0.02f);
        part.localScale = Vector3.one * size;
    }
}
