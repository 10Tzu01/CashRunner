using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Put this on an empty GameObject in the NewMap scene.
// Each day lasts dayDuration + GameData.DayTimeBonus seconds.
//   - As soon as the day's quota is earned, the exit OPENS: reaching the ExitZone ends the day
//     early and opens the shop page (Continue button starts the next day).
//   - If the day timer runs out first, an ESCAPE timer starts and the player must reach the exit
//     before it hits zero. Reaching it with the quota met -> shop. Quota missed, or escape timer
//     runs out -> lives set to 0 (MenuManager shows your Game Over screen).
// Money earned = GameData.playerScore gained since the day started, so AtmSystem needs no changes.
public class DayManager : MonoBehaviour
{
    [Header("Day Settings")]
    public float dayDuration = 180f;          // seconds per day
    public int baseQuota = 500;               // quota on day 1
    public int quotaIncreasePerDay = 250;     // added for each later day
    [Tooltip("Score multiplier gained per day (0.3 = Day 1 is 1.0x, Day 2 is 1.3x, Day 3 is 1.6x, ...).")]
    public float scoreMultiplierPerDay = 0.3f;

    [Header("Police Scaling")]
    public CopSpawner copSpawner;

    [Header("Escape Phase")]
    [Tooltip("Seconds the player gets to reach the exit after the day timer ends.")]
    public float escapeDuration = 30f;
    [Tooltip("Optional: a CHILD object (beam, arrow, glow) shown only while the exit is open (quota met, or escape phase). Do not use the trigger object itself.")]
    public GameObject exitMarker;

    [Header("Audio")]
    public BackgroundMusic backgroundMusic;

    [Header("Day Light Cycle")]
    [Tooltip("On = Night -> Day (street lights start on and turn off at sunrise). Off = Day -> Night.")]
    public bool nightToDay = true;
    public Light sunLight;
    public float sunYaw = -30f;
    public float startPitch = 15f;
    public float endPitch = 172f;
    public Gradient sunColor = CreateDefaultSunGradient();
    public AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f, 0.7f),
        new Keyframe(0.5f, 1.2f),
        new Keyframe(0.88f, 0.85f),
        new Keyframe(1f, 0.35f)
    );
    public AnimationCurve ambientIntensity = new AnimationCurve(
        new Keyframe(0f, 0.75f),
        new Keyframe(0.5f, 1.0f),
        new Keyframe(1f, 0.45f)
    );

    [Header("Street Lights")]
    [Tooltip("Day progress (0 = morning, 0.5 = noon, 0.7 = evening) when street lights turn on.")]
    [Range(0f, 1f)] public float streetLightsOnProgress = 0.65f;
    public static bool StreetLightsOn { get; private set; }

    [Header("HUD (assign from Canvas/Data)")]
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI quotaText;
    public TextMeshProUGUI objectiveText;

    [Header("HUD Labels")]
    public string dayPrefix = "Day ";
    public string quotaMetMessage = "QUOTA MET - HEAD TO THE EXIT!";
    public string escapeMessage = "GET TO THE EXIT!";

    [Header("Shop Page (assign from Canvas)")]
    public GameObject shopPanel;
    public TextMeshProUGUI shopTitleText;
    public TextMeshProUGUI shopSummaryText;
    [Tooltip("Do not also wire this in the Inspector's OnClick; DayManager hooks it itself.")]
    public Button continueButton;

    [Header("Shop Upgrades (assign from Canvas/ShopPanel)")]
    public Button timeUpgradeButton;     // +seconds on every day
    public Button speedUpgradeButton;    // +% player speed
    public Button extraButton;           // +1 life point (up to maxLives)
    public int maxUpgradeLevel = 5;
    public int timeUpgradeBaseCost = 300;
    public int speedUpgradeBaseCost = 300;
    public int lifeCost = 300;
    [Tooltip("Each level costs this many times more than the previous one.")]
    public float upgradeCostGrowth = 1.5f;
    public float dayTimeBonusPerLevel = 15f;
    public float speedBonusPerLevel = 0.10f;
    public string timeUpgradeTitle = "Longer Days";
    public string speedUpgradeTitle = "Faster Runner";
    public string lifeUpgradeTitle = "Extra Life";

    private float timeLeft;
    private float currentDayTotalDuration = 180f;
    private float escapeTimeLeft;
    private bool escaping;
    private bool exitOpen;
    private int dayStartCash;
    private bool dayActive;
    private bool shopOpen;
    private int lastDayEarned;
    private int lastQuota;

    public int Quota => baseQuota + (GameData.currentDay - 1) * quotaIncreasePerDay;
    public int DayEarned => GameData.playerPoint - dayStartCash;
    public bool IsExitOpen => exitOpen;
    public bool IsEscaping => escaping;

    private void Awake()
    {
        GameData.dayTimeBonusPerLevel = dayTimeBonusPerLevel;
        GameData.speedBonusPerLevel = speedBonusPerLevel;
        GameData.scoreMultiplierPerDay = scoreMultiplierPerDay;
    }

    private void Start()
    {
        if (backgroundMusic == null)
            backgroundMusic = FindFirstObjectByType<BackgroundMusic>();

        if (timeUpgradeButton != null) timeUpgradeButton.onClick.AddListener(BuyTimeUpgrade);
        if (speedUpgradeButton != null) speedUpgradeButton.onClick.AddListener(BuySpeedUpgrade);
        if (extraButton != null) extraButton.onClick.AddListener(BuyLife);
        if (continueButton != null) continueButton.onClick.AddListener(ContinueToNextDay);

        if (shopPanel != null) shopPanel.SetActive(false);

        StartDay();
    }

    private void Update()
    {
        UpdateHUD();
        UpdateDayLight();

        if (!dayActive || GameData.GamePause) return;   // waits while main menu / pause / shop is open
        if (GameData.playerLives <= 0) { dayActive = false; escaping = false; return; }

        if (escaping)
        {
            escapeTimeLeft -= Time.deltaTime;
            if (escapeTimeLeft <= 0f)
            {
                escapeTimeLeft = 0f;
                FailDay("Didn't reach the exit in time");
            }
            return;
        }

        timeLeft -= Time.deltaTime;

        // quota reached -> exit opens so the player can leave early
        if (!exitOpen && DayEarned >= Quota) SetExitOpen(true);

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            BeginEscape();
        }
    }

    // ---------- Day flow ----------

    private void StartDay()
    {
        currentDayTotalDuration = Mathf.Max(1f, dayDuration + GameData.DayTimeBonus);
        timeLeft = currentDayTotalDuration;
        dayStartCash = GameData.playerPoint;
        dayActive = true;
        escaping = false;
        SetExitOpen(false);
        UpdateDayLight();

        // clean slate for the cops each morning
        ClearWantedState();

        if (backgroundMusic != null)
            backgroundMusic.PlayNormalMusic();

        if (copSpawner != null)
            copSpawner.SpawnForDay(GameData.currentDay);
    }

    private void ClearWantedState()
    {
        GameData.wantedTimeLeft = 0f;
        GameData.playerSpotted = false;
        GameData.hasLastKnown = false;
        GameData.isRobbing = false;
    }

    private void BeginEscape()
    {
        escaping = true;
        escapeTimeLeft = escapeDuration;
        SetExitOpen(true);
        Debug.Log($"[Day] Day {GameData.currentDay} time is up. Reach the exit within {escapeDuration}s!");
    }

    // Called by ExitZone when the player enters the trigger.
    public void PlayerReachedExit()
    {
        if (!dayActive) return;
        bool quotaMet = DayEarned >= Quota;
        if (!escaping && !quotaMet) return;   // exit stays closed until quota is met or time is up

        escaping = false;
        dayActive = false;
        SetExitOpen(false);
        ClearWantedState();

        if (backgroundMusic != null)
            backgroundMusic.PlayNormalMusic();

        if (quotaMet) OpenShop();
        else FailDay($"Quota not met: {DayEarned}/{Quota}");
    }

    private void SetExitOpen(bool open)
    {
        exitOpen = open;
        if (exitMarker) exitMarker.SetActive(open);
    }

    private void FailDay(string reason)
    {
        dayActive = false;
        escaping = false;
        SetExitOpen(false);
        Debug.Log($"[Day] Day {GameData.currentDay} failed: {reason}");
        GameData.playerLives = 0;       // MenuManager.Update shows the Game Over page
    }

    private void OpenShop()
    {
        shopOpen = true;
        lastDayEarned = DayEarned;     // remembered so the summary stays correct after spending money
        lastQuota = Quota;
        RefreshShop();

        if (shopPanel != null) shopPanel.SetActive(true);
        SetPaused(true);
    }

    public void ContinueToNextDay()
    {
        if (!shopOpen) return;
        shopOpen = false;

        if (shopPanel != null) shopPanel.SetActive(false);
        GameData.currentDay++;
        StartDay();
        SetPaused(false);
    }

    // ---------- Shop upgrades ----------

    private int UpgradeCost(int baseCost, int level)
    {
        float raw = baseCost * Mathf.Pow(upgradeCostGrowth, level);
        return Mathf.RoundToInt(raw / 10f) * 10;
    }

    public void BuyTimeUpgrade()  { TryBuy(ref GameData.dayTimeLevel, timeUpgradeBaseCost); }
    public void BuySpeedUpgrade() { TryBuy(ref GameData.speedLevel, speedUpgradeBaseCost); }

    public void BuyLife()
    {
        if (!shopOpen || GameData.playerLives >= GameData.maxLives) return;
        if (GameData.playerPoint < lifeCost) return;

        GameData.playerPoint -= lifeCost;
        GameData.playerLives = Mathf.Min(GameData.maxLives, GameData.playerLives + 1);
        RefreshShop();
    }

    private void TryBuy(ref int level, int baseCost)
    {
        if (!shopOpen || level >= maxUpgradeLevel) return;
        int cost = UpgradeCost(baseCost, level);
        if (GameData.playerPoint < cost) return;

        GameData.playerPoint -= cost;
        level++;
        RefreshShop();
    }

    private void RefreshShop()
    {
        if (shopTitleText) shopTitleText.text = $"{dayPrefix}{GameData.currentDay} Complete!";
        if (shopSummaryText)
            shopSummaryText.text = $"Collected ${lastDayEarned} / ${lastQuota}\nPoints: {GameData.playerPoint}";

        RefreshUpgradeButton(
            timeUpgradeButton,
            $"{timeUpgradeTitle} (+{dayTimeBonusPerLevel:0}s)",
            GameData.dayTimeLevel,
            timeUpgradeBaseCost);

        RefreshUpgradeButton(
            speedUpgradeButton,
            $"{speedUpgradeTitle} (+{speedBonusPerLevel * 100f:0}%)",
            GameData.speedLevel,
            speedUpgradeBaseCost);

        RefreshLifeButton();
    }

    private void RefreshLifeButton()
    {
        if (!extraButton) return;
        bool full = GameData.playerLives >= GameData.maxLives;

        var label = extraButton.GetComponentInChildren<TextMeshProUGUI>();
        if (label)
            label.text = full ? $"{lifeUpgradeTitle}\nFULL ({GameData.playerLives}/{GameData.maxLives})"
                              : $"{lifeUpgradeTitle} (+1)\nLives {GameData.playerLives}/{GameData.maxLives}  -  {lifeCost} Pts";

        extraButton.interactable = !full && GameData.playerPoint >= lifeCost;
    }

    private void RefreshUpgradeButton(Button button, string title, int level, int baseCost)
    {
        if (!button) return;
        bool maxed = level >= maxUpgradeLevel;
        int cost = UpgradeCost(baseCost, level);

        var label = button.GetComponentInChildren<TextMeshProUGUI>();
        if (label)
            label.text = maxed ? $"{title}\nMAX ({level}/{maxUpgradeLevel})"
                               : $"{title}\nLv {level}/{maxUpgradeLevel}  -  {cost} Pts";

        button.interactable = !maxed && GameData.playerPoint >= cost;
    }

    private void SetPaused(bool paused)
    {
        GameData.GamePause = paused;
        Time.timeScale = paused ? 0f : 1f;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    private void UpdateHUD()
    {
        if (dayText) dayText.text = dayPrefix + GameData.currentDay;
        if (quotaText) quotaText.text = $"${Mathf.Max(0, DayEarned)} / ${Quota}";
        if (timeText)
        {
            int t = Mathf.CeilToInt(escaping ? escapeTimeLeft : timeLeft);
            timeText.text = $"{t / 60:00}:{t % 60:00}";
        }
        if (objectiveText)
        {
            if (escaping)
                objectiveText.text = escapeMessage;
            else if (exitOpen)
                objectiveText.text = quotaMetMessage;
            else
                objectiveText.text = "";
        }
    }

    private void UpdateDayLight()
    {
        float dayProgress = escaping ? 1f : Mathf.Clamp01(1f - (timeLeft / currentDayTotalDuration));
        float lightTime = nightToDay ? (1f - dayProgress) : dayProgress;
        StreetLightsOn = lightTime >= streetLightsOnProgress;

        if (sunLight == null) return;

        float pitch = Mathf.Lerp(startPitch, endPitch, lightTime);
        sunLight.transform.rotation = Quaternion.Euler(pitch, sunYaw, 0f);

        if (sunColor != null)
            sunLight.color = sunColor.Evaluate(lightTime);
        if (sunIntensity != null && sunIntensity.length > 0)
            sunLight.intensity = sunIntensity.Evaluate(lightTime);
        if (ambientIntensity != null && ambientIntensity.length > 0)
            RenderSettings.ambientIntensity = ambientIntensity.Evaluate(lightTime);
    }

    private static Gradient CreateDefaultSunGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.00f, 0.78f, 0.55f), 0.00f), // morning
                new GradientColorKey(new Color(1.00f, 0.96f, 0.88f), 0.50f), // noon
                new GradientColorKey(new Color(1.00f, 0.58f, 0.30f), 0.88f), // sunset
                new GradientColorKey(new Color(0.45f, 0.50f, 0.75f), 1.00f), // dusk
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f),
            }
        );
        return g;
    }
}
