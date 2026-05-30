using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    public event System.Action OnPlayerDied;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;

        if (currentHealth < 0f)
        {
            currentHealth = 0f;
        }

        Debug.Log("Player HP: " + currentHealth);

        if (currentHealth <= 0f)
        {
            Debug.Log("Player died.");
            OnPlayerDied?.Invoke();
        }
    }

    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    public bool IsDead()
    {
        return currentHealth <= 0f;
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
    }
}
