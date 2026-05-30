using UnityEngine;

[RequireComponent(typeof(BossActions))]
public class BossMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float stoppingDistance = 1f;

    private Transform playerTransform;
    private BossActions bossActions;
    private BossHealth bossHealth;

    private void Awake()
    {
        bossActions = GetComponent<BossActions>();
        bossHealth  = GetComponent<BossHealth>();
    }

    public void SetPlayerReference(Transform player)
    {
        playerTransform = player;
    }

    private void Update()
    {
        if (playerTransform == null) return;
        if (bossHealth != null && bossHealth.IsDead()) return;
        if (GameManager.Instance != null && !GameManager.Instance.FightActive) return;

        // Don't move while executing an action — let BossActions finish first
        if (bossActions.IsActing()) return;

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist <= stoppingDistance) return;

        // Walk toward player
        Vector3 direction = (playerTransform.position - transform.position).normalized;
        transform.position += direction * moveSpeed * Time.deltaTime;

        // Face the player
        transform.rotation = Quaternion.LookRotation(direction);
    }
}
