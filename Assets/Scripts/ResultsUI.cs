using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Results scene: shows Victory or Game Over with score, laps and time, plus Restart / Main Menu.</summary>
public class ResultsUI : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Gameplay";
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Texts")]
    public Text titleText;
    public Text reasonText;
    public Text scoreText;
    public Text lapsText;
    public Text coinsText;
    public Text timeText;

    [Header("Buttons")]
    public Button restartButton;
    public Button menuButton;

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        bool won = GameSession.HasResult && GameSession.Won;
        if (titleText != null)
        {
            titleText.text = won ? "VICTORY!" : "GAME OVER";
            titleText.color = won ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.3f, 0.3f);
        }
        if (reasonText != null) reasonText.text = GameSession.HasResult ? GameSession.Reason : "No race played yet";
        if (scoreText != null) scoreText.text = "Final Score:  " + GameSession.Score;
        if (lapsText != null) lapsText.text = "Laps Completed:  " + GameSession.LapsCompleted + " / " + GameSession.TotalLaps;
        if (coinsText != null) coinsText.text = "Coins Collected:  " + GameSession.CoinsCollected;
        if (timeText != null)
        {
            int seconds = Mathf.CeilToInt(GameSession.TimeRemaining);
            timeText.text = "Time Left:  " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        Bind(restartButton, () => SceneManager.LoadScene(gameSceneName));
        Bind(menuButton, () => SceneManager.LoadScene(menuSceneName));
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
