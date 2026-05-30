using UnityEngine;
using System;

public class BossHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 300f;

    private float currentHealth;

    // GameManager subscribes to this to detect fight end
    public event Action OnBossDied;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead()) return;

        currentHealth -= amount;

        if (currentHealth < 0f)
            currentHealth = 0f;

        Debug.Log("Boss took " + amount + " damage. HP: " + currentHealth + "/" + maxHealth);

        if (currentHealth <= 0f)
        {
            Debug.Log("Boss died.");
            OnBossDied?.Invoke();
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
