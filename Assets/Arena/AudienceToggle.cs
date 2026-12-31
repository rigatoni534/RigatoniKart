using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Switches the high quality audience on and off, and remembers the choice.
public class AudienceToggle : MonoBehaviour
{
    const string Setting = "HighQualityAudience";

    public RobotCrowd crowd;
    public Race race;
    public RectTransform chip;
    public M3Shape chipShape;
    public Text label;
    public Color offColour;
    public Color onOffColour;
    public Color onColour;
    public Color onOnColour;

    M3Spring spring;
    float showTime;

    void Start()
    {
        chip.GetComponent<Button>().onClick.AddListener(Toggle);
        crowd.HighQuality = PlayerPrefs.GetInt(Setting, 0) == 1;
        Refresh();
        chip.localScale = Vector3.zero;
    }

    void Update()
    {
        bool pressed = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
        foreach (Gamepad pad in Gamepad.all) pressed |= pad.selectButton.wasPressedThisFrame;
        if (pressed) Toggle();

        // Out of the way while racing, except just after a change.
        showTime -= Time.unscaledDeltaTime;
        bool visible = showTime > 0f || race.State != Race.Phase.Racing;
        chip.localScale = Vector3.one * Mathf.Max(0f, spring.Step(visible ? 1f : 0f));
    }

    public void Toggle()
    {
        crowd.HighQuality = !crowd.HighQuality;
        PlayerPrefs.SetInt(Setting, crowd.HighQuality ? 1 : 0);
        PlayerPrefs.Save();
        showTime = 3f;
        Refresh();
    }

    void Refresh()
    {
        bool on = crowd.HighQuality;
        label.text = on ? "Droids: " + crowd.Count.ToString("N0") + " (RIP your PC)  ·  H or View" : "High quality audience: Off  ·  H or View";
        chipShape.color = on ? onColour : offColour;
        label.color = on ? onOnColour : onOffColour;
        chip.sizeDelta = new Vector2(label.preferredWidth + 72f, chip.sizeDelta.y);
    }
}
