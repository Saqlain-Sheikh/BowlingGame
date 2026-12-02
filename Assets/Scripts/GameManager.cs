using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Scene references")]
    public PinStatus[] pins;
    public BallController ball;
    public TMP_Text scoreText;
    public TMP_Text levelText;
    public TMP_Text throwsText;

    [Header("Rules")]
    public int totalLevels = 3;
    public int throwsPerLevel = 2;
    public string resultSceneName = "Result";
    public float pinSettleTimeout = 4f;
    public float endOfGameDelay = 1.5f;
    public float resultDisplayTime = 1.2f;   // how long the per-throw result stays before the next throw

    private ThrowResultPopup popup;

    public int Score { get; private set; }
    public int CurrentLevel { get; private set; }
    public int ThrowsLeft { get; private set; }
    public bool IsGameOver { get; private set; }

    void Awake()
    {
        Time.timeScale = 1f;
        GameData.Reset();
        popup = ThrowResultPopup.Create();

        if (ball == null) ball = FindFirstObjectByType<BallController>();
        if (pins == null || pins.Length == 0)
        {
            pins = FindObjectsByType<PinStatus>(FindObjectsSortMode.None);
        }

        Score = 0;
        CurrentLevel = 1;
        ThrowsLeft = throwsPerLevel;
        IsGameOver = false;
    }

    void Start()
    {
        UpdateUI();
    }

    // Called by the ball once it has stopped (or fallen off the lane).
    public void OnBallSettled()
    {
        if (!IsGameOver)
        {
            StartCoroutine(ResolveThrow());
        }
    }

    IEnumerator ResolveThrow()
    {
        // Wait for the pins to stop moving (with a timeout so we never hang).
        float waited = 0f;
        while (waited < pinSettleTimeout && !PinsSettled())
        {
            waited += Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(0.3f);

        // Count the pins knocked down by this throw and remove them.
        int knocked = 0;
        foreach (PinStatus pin in pins)
        {
            if (pin == null || !pin.gameObject.activeSelf) continue;
            if (pin.CheckPin())
            {
                knocked++;
                pin.gameObject.SetActive(false);
            }
        }

        int throwNumber = throwsPerLevel - ThrowsLeft + 1;
        Score += knocked;
        ThrowsLeft--;

        bool allDown = StandingPins() == 0;
        bool levelOver = allDown || ThrowsLeft <= 0;

        // Show how many pins this throw knocked down.
        UpdateUI();
        if (popup != null)
        {
            if (allDown && throwNumber == 1) popup.Show("STRIKE!", new Color(1f, 0.85f, 0.2f));
            else if (allDown) popup.Show("SPARE!", new Color(0.3f, 0.9f, 1f));
            else if (knocked == 0) popup.Show("Miss", new Color(0.8f, 0.8f, 0.8f));
            else popup.Show(knocked + (knocked == 1 ? " Pin" : " Pins"), new Color(0.4f, 1f, 0.5f));
        }
        yield return new WaitForSeconds(resultDisplayTime);

        if (levelOver)
        {
            if (CurrentLevel >= totalLevels)
            {
                IsGameOver = true;
                UpdateUI();
                GameData.FinalScore = Score;
                GameData.TotalLevels = totalLevels;
                yield return new WaitForSeconds(Mathf.Max(0f, endOfGameDelay - resultDisplayTime));
                SceneManager.LoadScene(resultSceneName);
                yield break;
            }

            // Next level: fresh set of pins and throws.
            CurrentLevel++;
            ThrowsLeft = throwsPerLevel;
            foreach (PinStatus pin in pins)
            {
                if (pin != null) pin.ResetPin();
            }
        }

        UpdateUI();
        if (ball != null) ball.ResetBall();
    }

    private bool PinsSettled()
    {
        foreach (PinStatus pin in pins)
        {
            if (pin != null && pin.gameObject.activeSelf && pin.IsMoving) return false;
        }
        return true;
    }

    private int StandingPins()
    {
        int count = 0;
        foreach (PinStatus pin in pins)
        {
            if (pin != null && pin.gameObject.activeSelf) count++;
        }
        return count;
    }

    private void UpdateUI()
    {
        if (scoreText != null)  scoreText.text  = "Score: " + Score;
        if (levelText != null)  levelText.text  = "Level " + CurrentLevel + "/" + totalLevels;
        if (throwsText != null) throwsText.text = "Throws: " + ThrowsLeft;
    }

    // Restart the game from the first level.
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
