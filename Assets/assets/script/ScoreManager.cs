using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public int score = 0;

    public int AddScore(int points)
    {
        score += points;
        Debug.Log("Score: " + score);
        return score;
    }
}
