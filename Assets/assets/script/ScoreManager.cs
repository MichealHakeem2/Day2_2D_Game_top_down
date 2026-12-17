using System;
using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    public int score = 0;
    public event Action<int> ScoreChanged;

    public void Start()
    {
        if (scoreText == null)
        {
            GameObject scoreObj = GameObject.FindWithTag("score");
            if (scoreObj != null)
            {
                scoreText = scoreObj.GetComponent<TMP_Text>();
            }
        }

        UpdateScoreUI();
    }

    public int AddScore(int points)
    {
        score += points;
        Debug.Log("Score: " + score);
        UpdateScoreUI();
        ScoreChanged?.Invoke(score);
        return score;
    }

    void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = score.ToString();
    }
}
