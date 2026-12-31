using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The first screen: pick a map, then a racer. Left and right to look, A or Enter to choose, B or Escape to go back.
// X or F changes the frame rate mode.
public class MainMenu : MonoBehaviour
{
    const float FastestSpeed = 22f;
    const float FastestAcceleration = 18f;
    const float SharpestTurn = 160f;
    const string MapSetting = "Map";

    [Serializable]
    public class Map
    {
        public string scene;
        public RectTransform card;
        public M3Shape outline;
        public Button button;
    }

    [Header("Maps")]
    public CanvasGroup mapPage;
    public Map[] maps;
    public Color chosenOutline;
    public Color plainOutline;

    [Header("Racers")]
    public KartController kart;
    public KartCharacters characters;
    public CanvasGroup racerPage;
    public RectTransform racerCard;
    public Text racerName;
    public Text tagline;
    public RectTransform[] bars;
    public float barWidth = 608f;
    public M3Shape[] dots;
    public Color dotOn;
    public Color dotOff;
    public Button previous;
    public Button next;
    public Button go;

    [Header("Frame rate, in the order 30, 60, 120")]
    public Button[] rateButtons;
    public M3Shape[] rateShapes;
    public Text[] rateLabels;
    public Text rateNote;
    public Color rateOn;
    public Color onRateOn;
    public Color rateOff;
    public Color onRateOff;

    [Header("View")]
    public Transform view;
    public CanvasGroup cover;

    public bool PickingRacer { get; private set; }
    public int ChosenMap { get; private set; }

    readonly M3Spring[] fills = new M3Spring[3];
    M3Spring[] cardSprings;
    M3Spring racerSpring;
    M3Spring popSpring = new M3Spring(1f);
    float close;
    float coverAmount = 1f;
    bool stickCentred;
    bool leaving;

    void Start()
    {
        kart.Locked = true;
        cardSprings = new M3Spring[maps.Length];
        ChosenMap = Mathf.Clamp(PlayerPrefs.GetInt(MapSetting, 0), 0, maps.Length - 1);

        for (int i = 0; i < maps.Length; i++)
        {
            int map = i;
            maps[i].button.onClick.AddListener(() => { ChosenMap = map; PickMap(); });
        }
        previous.onClick.AddListener(() => Browse(-1));
        next.onClick.AddListener(() => Browse(1));
        go.onClick.AddListener(StartRace);
        for (int i = 0; i < rateButtons.Length; i++)
        {
            int rate = PerformanceSettings.Modes[i];
            rateButtons[i].onClick.AddListener(() => SetRate(rate));
        }

        racerPage.alpha = 0f;
        ShowRacer();
        ShowRate();
        LateUpdate();
    }

    void Update()
    {
        if (!leaving) ReadInput();
        else if (coverAmount >= 1f)
        {
            enabled = false;
            SceneLoader.Load(maps[ChosenMap].scene);
        }
    }

    void ReadInput()
    {
        int step = 0;
        bool choose = false;
        bool back = false;
        bool rate = false;
        float stick = 0f;
        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame) step = -1;
            if (pad.dpad.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame) step = 1;
            float x = pad.leftStick.x.ReadValue();
            if (Mathf.Abs(x) > Mathf.Abs(stick)) stick = x;
            choose |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            back |= pad.buttonEast.wasPressedThisFrame;
            rate |= pad.buttonWest.wasPressedThisFrame;
        }
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) step = -1;
            if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) step = 1;
            choose |= keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
            back |= keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame;
            rate |= keys.fKey.wasPressedThisFrame;
        }

        // One flick of the stick is one step.
        if (Mathf.Abs(stick) < 0.35f) stickCentred = true;
        else if (stickCentred && Mathf.Abs(stick) > 0.6f)
        {
            stickCentred = false;
            step = stick > 0f ? 1 : -1;
        }

        if (step != 0) Browse(step);
        if (rate)
        {
            int mode = Array.IndexOf(PerformanceSettings.Modes, PerformanceSettings.FrameRate);
            SetRate(PerformanceSettings.Modes[(mode + 1) % PerformanceSettings.Modes.Length]);
        }
        if (back) PickingRacer = false;
        else if (choose && PickingRacer) StartRace();
        else if (choose) PickMap();
    }

    void Browse(int step)
    {
        if (PickingRacer)
        {
            characters.Choose(characters.Chosen + step);
            popSpring.Value = 0.6f;
            ShowRacer();
        }
        else ChosenMap = (ChosenMap + step + maps.Length) % maps.Length;
    }

    void PickMap()
    {
        PickingRacer = true;
        PlayerPrefs.SetInt(MapSetting, ChosenMap);
    }

    void StartRace()
    {
        PlayerPrefs.Save();
        leaving = true;
    }

    void SetRate(int rate)
    {
        PerformanceSettings.Set(rate);
        ShowRate();
    }

    void ShowRacer()
    {
        racerName.text = characters.Current.name;
        tagline.text = characters.Current.tagline;
        for (int i = 0; i < dots.Length; i++) dots[i].color = i == characters.Chosen ? dotOn : dotOff;
    }

    void ShowRate()
    {
        for (int i = 0; i < rateShapes.Length; i++)
        {
            bool on = PerformanceSettings.Modes[i] == PerformanceSettings.FrameRate;
            rateShapes[i].color = on ? rateOn : rateOff;
            rateLabels[i].color = on ? onRateOn : onRateOff;
        }
        rateNote.text = PerformanceSettings.BestGraphics ? "Best graphics"
            : PerformanceSettings.LightEffects ? "Fewer effects, extra smooth" : "Balanced";
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        ShowPage(mapPage, !PickingRacer, dt);
        ShowPage(racerPage, PickingRacer, dt);
        coverAmount = Mathf.MoveTowards(coverAmount, leaving ? 1f : 0f, dt * 3f);
        cover.alpha = coverAmount;

        for (int i = 0; i < maps.Length; i++)
        {
            bool chosen = i == ChosenMap;
            maps[i].card.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, cardSprings[i].Step(chosen ? 1f : 0f, 300f, 0.55f));
            maps[i].outline.color = chosen ? chosenOutline : plainOutline;
        }

        racerCard.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, racerSpring.Step(PickingRacer ? 1f : 0f, 220f, 0.7f));
        kart.visuals.localScale = Vector3.one * popSpring.Step(1f, 320f, 0.45f);
        KartCharacters.Racer racer = characters.Current;
        Fill(0, racer.maxSpeed / FastestSpeed);
        Fill(1, racer.acceleration / FastestAcceleration);
        Fill(2, racer.turnSpeed / SharpestTurn);

        close = Mathf.Lerp(close, PickingRacer ? 1f : 0f, 1f - Mathf.Exp(-5f * dt));
        PlaceView();
    }

    static void ShowPage(CanvasGroup page, bool shown, float dt)
    {
        page.alpha = Mathf.MoveTowards(page.alpha, shown ? 1f : 0f, dt * 6f);
        page.interactable = page.blocksRaycasts = shown;
    }

    // Drifts slowly in front of the racer, and moves in close when picking one.
    void PlaceView()
    {
        float angle = Mathf.Lerp(180f, 150f, close) + Mathf.Sin(Time.unscaledTime * 0.35f) * 9f;
        Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.back;
        Vector3 target = kart.transform.position + Vector3.up * Mathf.Lerp(5.2f, 0.95f, close);
        Vector3 position = target + offset * Mathf.Lerp(9f, 4.1f, close) + Vector3.up * Mathf.Lerp(0.6f, 0.35f, close);
        target += Vector3.Cross(Vector3.up, target - position).normalized * (0.95f * close); // Leaves room for the card.
        view.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
    }

    void Fill(int index, float amount)
    {
        float width = barWidth * Mathf.Clamp(fills[index].Step(amount, 200f, 0.65f), 0.05f, 1f);
        bars[index].sizeDelta = new Vector2(width, bars[index].sizeDelta.y);
    }
}
