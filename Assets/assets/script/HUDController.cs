using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    public ScoreManager scoreManager;
    public PlayerHealth playerHealth;
    public RectTransform scorePanel;
    public Image healthFill;
    public TMP_Text healthValueText;
    public TMP_Text collectibleText;

    int collectedCount;
    int totalCollectibles;
    Coroutine pulseRoutine;

    void Start()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.HealthChanged += OnHealthChanged;
            OnHealthChanged(playerHealth.CurrentHealth, playerHealth.maxHealth);
        }

        if (scoreManager == null)
            scoreManager = FindFirstObjectByType<ScoreManager>();

        if (scoreManager != null)
            scoreManager.ScoreChanged += OnScoreChanged;

        Collectible[] collectibles = FindObjectsByType<Collectible>(FindObjectsSortMode.None);

        for (int i = 0; i < collectibles.Length; i++)
        {
            if (collectibles[i].points <= 0)
                continue;

            totalCollectibles++;
            collectibles[i].Collected += OnCollectibleCollected;
        }

        UpdateCollectibleText();
    }

    void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.HealthChanged -= OnHealthChanged;

        if (scoreManager != null)
            scoreManager.ScoreChanged -= OnScoreChanged;
    }

    void OnDisable()
    {
        if (scorePanel != null)
            scorePanel.localScale = Vector3.one;
    }

    void OnScoreChanged(int newScore)
    {
        if (scorePanel == null)
            return;

        if (pulseRoutine != null)
            StopCoroutine(pulseRoutine);

        scorePanel.localScale = Vector3.one;
        pulseRoutine = StartCoroutine(PulseScore());
    }

    void OnHealthChanged(int currentHealth, int maxHealth)
    {
        float ratio = 0f;

        if (maxHealth > 0)
            ratio = (float)currentHealth / maxHealth;

        if (healthFill != null)
            healthFill.fillAmount = Mathf.Clamp01(ratio);

        if (healthValueText != null)
            healthValueText.text = currentHealth + " / " + maxHealth;
    }

    void OnCollectibleCollected(Collectible collectible)
    {
        collectedCount++;
        UpdateCollectibleText();
    }

    void UpdateCollectibleText()
    {
        if (collectibleText != null)
            collectibleText.text = collectedCount + " / " + totalCollectibles;
    }

    IEnumerator PulseScore()
    {
        float duration = 0.25f;
        float amount = 0.1f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(time / duration);
            float scale = 1f + amount * Mathf.Sin(progress * Mathf.PI);
            scorePanel.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        scorePanel.localScale = Vector3.one;
        pulseRoutine = null;
    }
}
