using UnityEngine;

//Temporary script for testing
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackRange = 2.5f;
    [SerializeField] private float attackCooldown = 0.5f;

    private float lastAttackTime = -999f;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerTracker playerTracker;
    [SerializeField] private PlayerTrackerLLM playerTrackerLLM;
    [SerializeField] private BossHealth bossHealth;

    void Update()
    {
        if (playerHealth != null && playerHealth.IsDead())
            return;

        if (Input.GetKeyDown(KeyCode.Mouse0))
            TryAttack();
    }

    public bool TryAttack()
    {
        if (Time.time - lastAttackTime < attackCooldown)
            return false;

        lastAttackTime = Time.time;

        // Tell both trackers an attack happened
        if (playerTracker != null)
            playerTracker.RecordAttack();

        if (playerTrackerLLM != null)
            playerTrackerLLM.RecordAttack();

        if (bossHealth != null)
        {
            float dist = Vector3.Distance(transform.position, bossHealth.transform.position);
            if (dist <= attackRange)
            {
                bossHealth.TakeDamage(attackDamage);
                Debug.Log("Player hit boss for " + attackDamage);
            }
            else
            {
                Debug.Log("Attack missed, boss too far.");
            }
        }

        return true;
    }

    public void ResetAttack()
    {
        lastAttackTime = -999f;
    }
}
