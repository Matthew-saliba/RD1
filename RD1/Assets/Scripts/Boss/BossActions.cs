using UnityEngine;
using System.Collections;

public enum BossAction
{
    HeavyAttack,
    DodgeBack,
    ShieldBash,
    RangedAttack,
    AoeSlam
}

[RequireComponent(typeof(BossHealth))]
[RequireComponent(typeof(CharacterController))]
public class BossActions : MonoBehaviour
{
    [Header("Action Durations")]
    [SerializeField] private float heavyAttackDuration  = 1.2f;
    [SerializeField] private float dodgeBackDuration    = 0.5f;
    [SerializeField] private float shieldBashDuration   = 1.0f;
    [SerializeField] private float rangedAttackDuration = 1.0f;
    [SerializeField] private float aoeSlamDuration      = 1.5f;

    [Header("Ranges")]
    [SerializeField] private float heavyAttackRange  = 2.5f;
    [SerializeField] private float dodgeBackDistance = 3f;
    [SerializeField] private float shieldBashRange   = 2.5f;
    [SerializeField] private float rangedAttackRange = 7f;
    [SerializeField] private float aoeSlamRadius     = 4f;

    [Header("Damage")]
    [SerializeField] private float heavyAttackDamage  = 15f;
    [SerializeField] private float shieldBashDamage   = 8f;
    [SerializeField] private float rangedAttackDamage = 8f;
    [SerializeField] private float aoeSlamDamage      = 18f;

    private Transform playerTransform;
    private PlayerHealth playerHealth;
    private CharacterController cc;
    private bool isActing = false;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();
    }

    public void SetPlayerReference(Transform pTransform, PlayerHealth pHealth)
    {
        playerTransform = pTransform;
        playerHealth    = pHealth;
    }

    public void ExecuteAction(BossAction action)
    {
        if (isActing) return;

        Debug.Log("Boss executing: " + action);

        switch (action)
        {
            case BossAction.HeavyAttack:  StartCoroutine(DoHeavyAttack());  break;
            case BossAction.DodgeBack:    StartCoroutine(DoDodgeBack());    break;
            case BossAction.ShieldBash:   StartCoroutine(DoShieldBash());   break;
            case BossAction.RangedAttack: StartCoroutine(DoRangedAttack()); break;
            case BossAction.AoeSlam:      StartCoroutine(DoAoeSlam());      break;
        }
    }

    private IEnumerator DoHeavyAttack()
    {
        isActing = true;

        yield return new WaitForSeconds(heavyAttackDuration * 0.5f);

        if (playerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= heavyAttackRange)
                playerHealth.TakeDamage(heavyAttackDamage);
        }

        yield return new WaitForSeconds(heavyAttackDuration * 0.5f);
        isActing = false;
    }

    private IEnumerator DoDodgeBack()
    {
        isActing = true;

        if (playerTransform != null)
        {
            Vector3 awayDir = (transform.position - playerTransform.position).normalized;
            awayDir.y = 0f;

            float elapsed    = 0f;
            float dodgeSpeed = dodgeBackDistance / dodgeBackDuration;

            while (elapsed < dodgeBackDuration)
            {
                Vector3 move = awayDir * dodgeSpeed * Time.deltaTime;
                move.y = -9.81f * Time.deltaTime;
                cc.Move(move);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(dodgeBackDuration);
        }

        isActing = false;
    }

    private IEnumerator DoShieldBash()
    {
        isActing = true;

        yield return new WaitForSeconds(shieldBashDuration * 0.5f);

        if (playerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= shieldBashRange)
                playerHealth.TakeDamage(shieldBashDamage);
        }

        yield return new WaitForSeconds(shieldBashDuration * 0.5f);
        isActing = false;
    }

    private IEnumerator DoRangedAttack()
    {
        isActing = true;

        yield return new WaitForSeconds(rangedAttackDuration * 0.5f);

        if (playerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= rangedAttackRange)
                playerHealth.TakeDamage(rangedAttackDamage);
        }

        yield return new WaitForSeconds(rangedAttackDuration * 0.5f);
        isActing = false;
    }

    private IEnumerator DoAoeSlam()
    {
        isActing = true;

        yield return new WaitForSeconds(aoeSlamDuration * 0.6f);

        if (playerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= aoeSlamRadius)
                playerHealth.TakeDamage(aoeSlamDamage);
        }

        yield return new WaitForSeconds(aoeSlamDuration * 0.4f);
        isActing = false;
    }

    public bool IsActing()
    {
        return isActing;
    }
}
