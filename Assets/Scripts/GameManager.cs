using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the 60-second round timer, score, pause state, and end-of-round UI.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("Round Settings")]
    [SerializeField] private float roundDuration = 60f;

    [Header("HUD")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;

    [Header("End of Round UI")]
    [SerializeField] private GameObject endOfRoundPanel;
    [SerializeField] private TMP_Text finalScoreText;

    private int _score;
    private float _remainingTime;
    private bool _isRoundOver;

    private void OnEnable()
    {
        TableOrder.OnOrderDelivered += AddScore;
    }

    private void OnDisable()
    {
        TableOrder.OnOrderDelivered -= AddScore;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        _score = 0;
        _remainingTime = roundDuration;
        _isRoundOver = false;

        if (endOfRoundPanel != null)
        {
            endOfRoundPanel.SetActive(false);
        }

        UpdateScoreUI();
        UpdateTimerUI();
    }

    private void Update()
    {
        if (_isRoundOver)
        {
            return;
        }

        _remainingTime -= Time.deltaTime;
        if (_remainingTime <= 0f)
        {
            _remainingTime = 0f;
            EndRound();
        }

        UpdateTimerUI();
    }

    public void AddScore(int points)
    {
        if (_isRoundOver)
        {
            return;
        }

        _score += points;
        UpdateScoreUI();
    }

    public void RestartRound()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.OpenURL("javascript:window.close();");
#else
        Application.Quit();
#endif
        Debug.Log("[GameManager] QuitGame called.");
    }

    private void EndRound()
    {
        _isRoundOver = true;
        Time.timeScale = 0f;

        if (endOfRoundPanel != null)
        {
            endOfRoundPanel.SetActive(true);
        }

        if (finalScoreText != null)
        {
            finalScoreText.text = $"FINAL SCORE: {_score}";
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"SCORE: {_score}";
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            int totalSeconds = Mathf.CeilToInt(_remainingTime);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }
}
