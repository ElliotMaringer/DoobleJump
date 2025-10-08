using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central UI/gameflow controller:
/// - Tracks and displays current height-based score and best-ever high score.
/// - Shows a Game Over panel and supports restarting the scene.
/// - Persists high score via PlayerPrefs.
/// </summary>
public class DoodleLogic : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI scoreText;      // current height (int)
    public TextMeshProUGUI highScoreText;  // best height (int)
    public GameObject gameOverScreen;      // panel with restart button

    // Runtime values
    private int score;       // floor(maxY)
    private int highScore;   // persisted via PlayerPrefs

    [Header("Labels")]
    public string scoreLabel = "Score: ";
    public string highScoreLabel = "High Score: ";

    const string HS_KEY = "HighScore";

    void Awake()
    {
        // Load previously-saved high score and prime labels.
        highScore = PlayerPrefs.GetInt(HS_KEY, 0);
        if (highScoreText) highScoreText.text = $"{highScoreLabel}{highScore}";
        if (scoreText) scoreText.text = $"{scoreLabel}{0}";
        if (gameOverScreen) gameOverScreen.SetActive(false);
    }

    /// <summary>
    /// Update score when the player reaches a new maximum world Y.
    /// </summary>
    public void RegisterHeight(float yWorld)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(yWorld));
        if (s <= score) return;

        score = s;
        if (scoreText) scoreText.text = $"{scoreLabel}{score}";

        // Record and display new high score immediately.
        if (score > highScore)
        {
            highScore = score;
            if (highScoreText) highScoreText.text = $"{highScoreLabel}{highScore}";
        }
    }

    /// <summary>
    /// Show the Game Over panel and persist the best-ever score.
    /// </summary>
    public void GameOver()
    {
        int saved = PlayerPrefs.GetInt(HS_KEY, 0);
        if (highScore > saved)
        {
            PlayerPrefs.SetInt(HS_KEY, highScore);
            PlayerPrefs.Save();
        }

        if (gameOverScreen) gameOverScreen.SetActive(true);

        // Pause the simulation; UI remains responsive.
        Time.timeScale = 0f;
    }

    /// <summary>
    /// Reloads the active scene and resumes time.
    /// Hook this to the Button's OnClick.
    /// </summary>
    public void Restart()
    {
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.name);
    }
}
