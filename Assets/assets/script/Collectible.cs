using System;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public int points = 10;
    public int healAmount = 0;
    public string itemName = "Crystal";
    public event Action<Collectible> Collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null)
            return;

        if (healAmount > 0)
            player.Heal(healAmount);

        if (points > 0)
        {
            ScoreManager score = FindFirstObjectByType<ScoreManager>();
            if (score != null)
                score.AddScore(points);
        }

        Debug.Log("Collected " + itemName);
        Collected?.Invoke(this);
        Destroy(gameObject);
    }
}
