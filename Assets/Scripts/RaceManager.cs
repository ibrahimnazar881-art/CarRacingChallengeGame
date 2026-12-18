using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RaceState { Countdown, Racing, Paused, Finished }

/// <summary>
/// Game-state brain of the Gameplay scene: countdown, race timer, score, pause,
/// winning (3 laps) and losing (time out / car destroyed) conditions, restart and scene changes.
/// </summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Rules")]
    [SerializeField] private float raceTimeSeconds = 90f;
    [SerializeField] private int countdownFrom = 3;

    [Header("Scoring")]
    [SerializeField] private int pointsPerCoin = 10;
    [SerializeField] private int pointsPerLap = 100;
    [SerializeField] private int pointsPerSecondLeft = 5;

    [Header("Scenes")]
    [SerializeField] private string menuSceneName = "MainMenu";
    [SerializeField] private string resultsSceneName = "Results";

    public RaceState State { get; private set; } = RaceState.Countdown;
    public float TimeRemaining { get; private set; }
    public int Score { get; private set; }
    public int CoinsCollected { get; private set; }
    public string CountdownLabel { get; private set; } = "";
    public bool IsRacing => State == RaceState.Racing;

    public event Action<RaceState> StateChanged;
    public event Action<int> ScoreChanged;
    public event Action<int, int> LapCompleted;   // forwarded from LapManager (completed, total)

    private CarController car;
    private CarHealth health;
    private LapManager lapManager;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        GameSession.Reset();
        TimeRemaining = raceTimeSeconds;
    }

    private void Start()
    {
        car = FindFirstObjectByType<CarController>();
        if (car != null) health = car.GetComponent<CarHealth>();
        lapManager = LapManager.Instance;

        if (lapManager != null)
        {
            lapManager.LapCompleted += OnLapCompleted;
            lapManager.RaceCompleted += OnRaceCompleted;
        }
        if (health != null) health.Died += OnCarDestroyed;

        StartCoroutine(CountdownRoutine());
    }

    private void OnDestroy()
    {
        if (lapManager != null)
        {
            lapManager.LapCompleted -= OnLapCompleted;
            lapManager.RaceCompleted -= OnRaceCompleted;
        }
        if (health != null) health.Died -= OnCarDestroyed;

        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (GameInput.PausePressed) TogglePause();
        if (State != RaceState.Racing) return;

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            Finish(false, "Time is up!");
        }
    }

    // ---------------------------------------------------------------- flow
    private IEnumerator CountdownRoutine()
    {
        SetState(RaceState.Countdown);
        if (car != null) car.ControlEnabled = false;

        for (int i = countdownFrom; i > 0; i--)
        {
            CountdownLabel = i.ToString();
            AudioManager.Instance.PlayCountdown(false);
            yield return new WaitForSeconds(1f);
        }

        CountdownLabel = "GO!";
        AudioManager.Instance.PlayCountdown(true);
        if (car != null) car.ControlEnabled = true;
        SetState(RaceState.Racing);

        yield return new WaitForSeconds(0.8f);
        if (State != RaceState.Finished) CountdownLabel = "";
    }

    private void SetState(RaceState newState)
    {
        State = newState;
        StateChanged?.Invoke(newState);
    }

    public void TogglePause()
    {
        if (State == RaceState.Racing) Pause();
        else if (State == RaceState.Paused) Resume();
    }

    public void Pause()
    {
        if (State != RaceState.Racing) return;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        SetState(RaceState.Paused);
    }

    public void Resume()
    {
        if (State != RaceState.Paused) return;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SetState(RaceState.Racing);
    }

    public void RestartRace()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(menuSceneName);
    }

    // ---------------------------------------------------------------- scoring
    public void AddCoin(int coinValue)
    {
        CoinsCollected += coinValue;
        AddScore(pointsPerCoin * coinValue);
    }

    private void AddScore(int amount)
    {
        Score += amount;
        ScoreChanged?.Invoke(Score);
    }

    private void OnLapCompleted(int completed, int total)
    {
        AddScore(pointsPerLap);
        LapCompleted?.Invoke(completed, total);
    }

    private void OnRaceCompleted() { Finish(true, "You completed all laps!"); }
    private void OnCarDestroyed() { Finish(false, "Your car was destroyed!"); }

    // ---------------------------------------------------------------- end of race
    private void Finish(bool won, string reason)
    {
        if (State == RaceState.Finished) return;

        if (won) AddScore(Mathf.CeilToInt(TimeRemaining) * pointsPerSecondLeft);

        GameSession.HasResult = true;
        GameSession.Won = won;
        GameSession.Score = Score;
        GameSession.CoinsCollected = CoinsCollected;
        GameSession.LapsCompleted = lapManager != null ? lapManager.CompletedLaps : 0;
        GameSession.TotalLaps = lapManager != null ? lapManager.TotalLaps : 3;
        GameSession.TimeRemaining = TimeRemaining;
        GameSession.Reason = reason;

        if (car != null) car.ControlEnabled = false;
        CountdownLabel = won ? "FINISH!" : "GAME OVER";
        SetState(RaceState.Finished);

        if (won) AudioManager.Instance.PlayVictory();
        else AudioManager.Instance.PlayGameOver();

        StartCoroutine(LoadResults());
    }

    private IEnumerator LoadResults()
    {
        yield return new WaitForSecondsRealtime(2.2f);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(resultsSceneName);
    }
}
