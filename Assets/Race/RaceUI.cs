using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shows the race on screen in a Material 3 Expressive style. Race.cs decides what happens; this only displays it.
public class RaceUI : MonoBehaviour
{
    const float HiddenOffset = 260f;

    public Race race;

    [Header("While driving")]
    public RectTransform lapChip;
    public M3Shape lapBadge;
    public Text lapNumber;
    public Text lapCount;
    public M3WavyProgress lapProgress;
    public RectTransform timeChip;
    public Text time;
    public RectTransform bestChip;
    public Text best;

    [Header("Countdown")]
    public CanvasGroup countdown;
    public M3Shape countdownShape;
    public Text countdownText;

    [Header("Messages")]
    public RectTransform banner;
    public M3Shape bannerShape;
    public Text bannerTitle;
    public Text bannerDetail;

    [Header("Results")]
    public RectTransform results;
    public CanvasGroup resultsGroup;
    public Text total;
    public RectTransform rowTemplate;
    public float rowSpacing = 94f;
    public Button againButton;

    [Header("Colours")]
    public Color primary;
    public Color onPrimary;
    public Color tertiary;
    public Color onTertiary;
    public Color message;
    public Color onMessage;
    public Color error;
    public Color onError;
    public Color row;
    public Color onRow;

    static readonly M3Shape.Form[] countdownForms =
    {
        M3Shape.Form.Burst, M3Shape.Form.Sunny, M3Shape.Form.Clover, M3Shape.Form.Cookie
    };

    readonly List<RectTransform> rows = new List<RectTransform>();
    M3Spring hudSpring = new M3Spring(HiddenOffset);
    M3Spring bestSpring;
    M3Spring badgeSpring = new M3Spring(1f);
    M3Spring countSpring;
    M3Spring morphSpring;
    M3Spring bannerSpring;
    M3Spring resultsSpring;
    M3Spring progressSpring;

    Vector2 lapHome;
    Vector2 timeHome;
    int shownCount = -1;
    int shownLap = 1;
    float goTime;
    float lapMessageTime;
    float spin;
    bool resultsShown;

    void Start()
    {
        lapHome = lapChip.anchoredPosition;
        timeHome = timeChip.anchoredPosition;
        lapCount.text = "of " + race.laps + " laps";
        againButton.onClick.AddListener(race.Restart);

        for (int i = 0; i < race.laps; i++)
        {
            RectTransform copy = Instantiate(rowTemplate, rowTemplate.parent);
            copy.anchoredPosition += Vector2.down * rowSpacing * i;
            var shape = copy.GetComponent<M3Shape>();
            shape.topRadius = i == 0 ? 36f : 10f;
            shape.bottomRadius = i == race.laps - 1 ? 36f : 10f;
            rows.Add(copy);
        }
        rowTemplate.gameObject.SetActive(false);
        results.sizeDelta += Vector2.up * rowSpacing * (race.laps - 1);
        LateUpdate();
    }

    void LateUpdate()
    {
        spin += 14f * Time.unscaledDeltaTime;
        UpdateDriving();
        UpdateCountdown();
        UpdateBanner();
        UpdateResults();
    }

    void UpdateDriving()
    {
        float slide = hudSpring.Step(race.State == Race.Phase.Finished ? HiddenOffset : 0f, 200f, 0.75f);
        lapChip.anchoredPosition = lapHome + Vector2.up * slide;
        timeChip.anchoredPosition = timeHome + Vector2.up * slide;

        if (race.Lap != shownLap)
        {
            if (race.Lap > shownLap) lapMessageTime = 2f;
            shownLap = race.Lap;
            badgeSpring.Value = 1.5f;
        }
        lapNumber.text = race.Lap.ToString();
        lapNumber.transform.localScale = lapBadge.transform.localScale = Vector3.one * badgeSpring.Step(1f, 300f, 0.45f);
        lapBadge.Morph(M3Shape.Form.Cookie, M3Shape.Form.Cookie, 0f, spin);
        lapProgress.progress = Mathf.Clamp01(progressSpring.Step(race.LapProgress, 120f, 1f));
        time.text = Format(race.RaceTime);

        bool hasBest = race.LapTimes.Count > 0;
        if (hasBest) best.text = "Best lap  " + Format(BestLap());
        bestChip.localScale = Vector3.one * Mathf.Max(0f, bestSpring.Step(hasBest ? 1f : 0f));
    }

    void UpdateCountdown()
    {
        int count = race.State == Race.Phase.Countdown ? Mathf.Max(1, Mathf.CeilToInt(race.CountdownLeft)) : 0;
        if (count != shownCount)
        {
            goTime = shownCount > 0 && count == 0 && race.State == Race.Phase.Racing ? 0.9f : 0f;
            shownCount = count;
            countSpring.Value = 0.55f;
            morphSpring = new M3Spring(0f);
            countdownText.text = count > 0 ? count.ToString() : "GO!";
            countdownText.fontSize = count > 0 ? 150 : 96;
            countdownShape.color = count > 0 ? primary : tertiary;
            countdownText.color = count > 0 ? onPrimary : onTertiary;
        }
        goTime -= Time.unscaledDeltaTime;

        bool visible = count > 0 || goTime > 0f;
        countdown.alpha = Mathf.MoveTowards(countdown.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        float size = countSpring.Step(count > 0 ? 1f : visible ? 1.2f : 1.5f, 260f, 0.5f);
        countdown.transform.localScale = Vector3.one * size;

        M3Shape.Form to = countdownForms[count % countdownForms.Length];
        M3Shape.Form from = countdownForms[(count + 1) % countdownForms.Length];
        float morph = Mathf.Clamp(morphSpring.Step(1f, 160f, 0.6f), 0f, 1.3f);
        countdownShape.Morph(from, to, Mathf.Clamp01(morph), spin * 2f + morph * 60f);
    }

    void UpdateBanner()
    {
        lapMessageTime -= Time.unscaledDeltaTime;
        bool racing = race.State == Race.Phase.Racing;
        bool warning = racing && (race.MissedCheckpoint || race.WrongWay);
        bool lap = racing && lapMessageTime > 0f && race.LapTimes.Count > 0;

        if (warning)
        {
            SetBanner(race.MissedCheckpoint ? "Missed checkpoint" : "Wrong way", "Press Y or R to go back", error, onError);
        }
        else if (lap)
        {
            string lapTime = Format(race.LapTimes[race.LapTimes.Count - 1]);
            SetBanner(race.Lap == race.laps ? "Final lap!" : "Lap " + race.Lap, "Last lap  " + lapTime, message, onMessage);
        }
        banner.localScale = Vector3.one * Mathf.Max(0f, bannerSpring.Step(warning || lap ? 1f : 0f, 380f, 0.65f));
    }

    void SetBanner(string title, string detail, Color container, Color content)
    {
        bannerTitle.text = title;
        bannerDetail.text = detail;
        bannerShape.color = container;
        bannerTitle.color = bannerDetail.color = content;
        float width = Mathf.Max(bannerTitle.preferredWidth, bannerDetail.preferredWidth);
        banner.sizeDelta = new Vector2(width + 128f, banner.sizeDelta.y);
    }

    void UpdateResults()
    {
        bool finished = race.State == Race.Phase.Finished;
        if (finished != resultsShown)
        {
            resultsShown = finished;
            resultsGroup.interactable = resultsGroup.blocksRaycasts = finished;
            if (finished) FillResults();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(finished ? againButton.gameObject : null);
            }
        }
        float shown = resultsSpring.Step(finished ? 1f : 0f, 200f, 0.7f);
        resultsGroup.alpha = Mathf.Clamp01(shown * 1.5f);
        results.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, shown);
    }

    void FillResults()
    {
        total.text = Format(race.RaceTime);
        float bestLap = BestLap();
        for (int i = 0; i < rows.Count; i++)
        {
            bool isBest = race.LapTimes[i] == bestLap;
            rows[i].GetComponent<M3Shape>().color = isBest ? tertiary : row;
            Text[] labels = rows[i].GetComponentsInChildren<Text>();
            labels[0].text = "Lap " + (i + 1) + (isBest ? "  ·  Best" : "");
            labels[1].text = Format(race.LapTimes[i]);
            labels[0].color = labels[1].color = isBest ? onTertiary : onRow;
        }
    }

    float BestLap()
    {
        float fastest = float.MaxValue;
        foreach (float lapTime in race.LapTimes) fastest = Mathf.Min(fastest, lapTime);
        return fastest;
    }

    static string Format(float seconds)
    {
        int hundredths = Mathf.FloorToInt(seconds * 100f);
        return $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
    }
}
