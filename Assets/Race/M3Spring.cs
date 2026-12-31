using UnityEngine;

// The bouncy motion used across the race screens.
public struct M3Spring
{
    public float Value;
    float velocity;

    public M3Spring(float value)
    {
        Value = value;
        velocity = 0f;
    }

    // Lower damping bounces more; 1 doesn't bounce at all.
    public float Step(float target, float stiffness = 380f, float damping = 0.7f)
    {
        float left = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        while (left > 0f)
        {
            float dt = Mathf.Min(left, 0.008f);
            velocity += (stiffness * (target - Value) - 2f * damping * Mathf.Sqrt(stiffness) * velocity) * dt;
            Value += velocity * dt;
            left -= dt;
        }
        return Value;
    }
}
