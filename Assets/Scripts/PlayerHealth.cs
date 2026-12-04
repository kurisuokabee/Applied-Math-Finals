
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private int startingLives = 3;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;

    public int CurrentLives { get; private set; }

    public bool IsAlive => CurrentHealth > 0f && CurrentLives > 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        CurrentHealth = maxHealth;
        CurrentLives = startingLives;
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive || damage <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);

        if (CurrentHealth <= 0f)
        {
            LoseLife();
        }
    }

    public void LoseLife()
    {
        CurrentLives--;

        if (CurrentLives > 0)
        {
            CurrentHealth = maxHealth;
        }
        else
        {
            FindAnyObjectByType<GameRestartManager>()
                ?.RestartGame();
        }
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f)
            return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }

    public void AddLife()
    {
        CurrentLives++;
    }

    public void RestoreHealth()
    {
        CurrentHealth = maxHealth;
    }
}
