using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultManager : MonoBehaviour
{
    public TMP_Text finalScoreText;
    public string gameplaySceneName = "Gameplay";
    public string menuSceneName = "MainMenu";

    void Start()
    {
        if (finalScoreText != null)
        {
            finalScoreText.text = "Final Score: " + GameData.FinalScore;
        }
    }

    public void PlayAgain()
    {
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }
}
