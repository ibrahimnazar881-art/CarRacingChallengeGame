using UnityEngine;
using UnityEngine.UI;

/// <summary>Main menu logic: Play, Instructions, Settings (volume) and Exit.</summary>
public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Gameplay";

    [Header("Buttons")]
    public Button playButton;
    public Button instructionsButton;
    public Button settingsButton;
    public Button exitButton;
    public Button closeInstructionsButton;
    public Button closeSettingsButton;

    [Header("Panels")]
    public GameObject instructionsPanel;
    public GameObject settingsPanel;
    public Slider volumeSlider;

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (instructionsPanel != null) instructionsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (volumeSlider != null)
        {
            volumeSlider.value = PlayerPrefs.GetFloat(AudioManager.VolumeKey, 1f);
            volumeSlider.onValueChanged.AddListener(AudioManager.SetMasterVolume);
        }

        Bind(playButton, () => UnityEngine.SceneManagement.SceneManager.LoadScene(gameSceneName));
        Bind(instructionsButton, () => SetPanel(instructionsPanel, true));
        Bind(settingsButton, () => SetPanel(settingsPanel, true));
        Bind(closeInstructionsButton, () => SetPanel(instructionsPanel, false));
        Bind(closeSettingsButton, () => SetPanel(settingsPanel, false));
        Bind(exitButton, QuitGame);
    }

    private static void SetPanel(GameObject panel, bool visible)
    {
        if (panel != null) panel.SetActive(visible);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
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
