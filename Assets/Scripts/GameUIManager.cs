using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Racing HUD and pause menu. Values are refreshed at a fixed interval (not every frame);
/// score, lap banner and pause panel are event driven.
/// All references are assigned automatically by the Editor builder (Racing > Build Entire Project).
/// </summary>
public class GameUIManager : MonoBehaviour
{
    [Header("HUD texts")]
    public Text speedText;
    public Text scoreText;
    public Text lapText;
    public Text timerText;
    public Text countdownText;
    public Text bannerText;
    public Text healthText;

    [Header("HUD bars")]
    public Image healthFill;
    public Image nitroFill;

    [Header("Pause menu")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button restartButton;
    public Button menuButton;

    [SerializeField] private float refreshInterval = 0.05f;

    private RaceManager race;
    private CarController car;
    private CarHealth health;
    private NitroController nitro;
    private float refreshTimer;
    private Coroutine bannerRoutine;

    private void Start()
    {
        race = RaceManager.Instance;
        car = FindFirstObjectByType<CarController>();
        if (car != null)
        {
            health = car.GetComponent<CarHealth>();
            nitro = car.GetComponent<NitroController>();
        }

        if (race != null)
        {
            race.ScoreChanged += OnScoreChanged;
            race.StateChanged += OnStateChanged;
            race.LapCompleted += OnLapCompleted;
        }

        Bind(resumeButton, () => { if (race != null) race.Resume(); });
        Bind(restartButton, () => { if (race != null) race.RestartRace(); });
        Bind(menuButton, () => { if (race != null) race.QuitToMenu(); });

        if (pausePanel != null) pausePanel.SetActive(false);
        if (bannerText != null) bannerText.text = "";
        OnScoreChanged(0);
        Refresh();
    }

    private void OnDestroy()
    {
        if (race == null) return;
        race.ScoreChanged -= OnScoreChanged;
        race.StateChanged -= OnStateChanged;
        race.LapCompleted -= OnLapCompleted;
    }

    private void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = refreshInterval;
        Refresh();
    }

    private void Refresh()
    {
        if (car != null && speedText != null)
            speedText.text = Mathf.RoundToInt(car.SpeedKmh).ToString("000");

        if (health != null)
        {
            if (healthFill != null)
            {
                healthFill.fillAmount = health.Health01;
                healthFill.color = Color.Lerp(new Color(0.9f, 0.15f, 0.15f), new Color(0.2f, 0.85f, 0.3f), health.Health01);
            }
            if (healthText != null) healthText.text = Mathf.CeilToInt(health.Health01 * 100f) + "%";
        }

        if (nitro != null && nitroFill != null) nitroFill.fillAmount = nitro.Energy01;

        if (race != null)
        {
            if (timerText != null)
            {
                int seconds = Mathf.CeilToInt(race.TimeRemaining);
                timerText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
                timerText.color = race.TimeRemaining <= 15f ? new Color(1f, 0.3f, 0.3f) : Color.white;
            }
            if (countdownText != null) countdownText.text = race.CountdownLabel;

            LapManager laps = LapManager.Instance;
            if (lapText != null && laps != null) lapText.text = "LAP " + laps.CurrentLap + "/" + laps.TotalLaps;
        }
    }

    private void OnScoreChanged(int score)
    {
        if (scoreText != null) scoreText.text = "SCORE  " + score;
    }

    private void OnStateChanged(RaceState state)
    {
        if (pausePanel != null) pausePanel.SetActive(state == RaceState.Paused);
    }

    private void OnLapCompleted(int completed, int total)
    {
        if (completed >= total) return; // the finish message is shown by the countdown text
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(ShowBanner("LAP " + completed + " COMPLETE!"));
    }

    private IEnumerator ShowBanner(string message)
    {
        if (bannerText != null) bannerText.text = message;
        yield return new WaitForSecondsRealtime(1.6f);
        if (bannerText != null) bannerText.text = "";
        bannerRoutine = null;
    }

    private static void Bind(Button button, System.Action action)
    {
        if (button == null) return;
        button.onClick.AddListener(() =>
        {
            AudioManager.Instance.PlayButton();
            action();
        });
    }
}
