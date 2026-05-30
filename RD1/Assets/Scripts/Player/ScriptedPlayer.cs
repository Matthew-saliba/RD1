using UnityEngine;

//Simulation Player for automated runs
[RequireComponent(typeof(CharacterController))]
public class ScriptedPlayer : MonoBehaviour
{
    public enum Playstyle { Aggressive, Defensive, Evasive }

    [Header("Settings")]
    [SerializeField] public Playstyle currentPlaystyle = Playstyle.Aggressive;

    [Header("Aggressive Settings")]
    [SerializeField] private float aggressiveAttackInterval = 0.5f;
    [SerializeField] private float aggressiveDodgeChance    = 0.05f;
    [SerializeField] private float aggressiveChaseDistance  = 1.5f;

    [Header("Defensive Settings")]
    [SerializeField] private float defensiveAttackInterval  = 9f;
    [SerializeField] private float defensiveDodgeChance     = 0.15f;
    [SerializeField] private float defensivePreferredRange  = 9f;
    [SerializeField] private float defensiveAttackRunRange  = 2f;
    [SerializeField] private float defensiveKiteSpeed       = 6f;  // faster than boss to maintain distance

    [Header("Evasive Settings")]
    [SerializeField] private float evasiveAttackInterval    = 3f;
    [SerializeField] private float evasiveDodgeChance       = 0.8f;
    [SerializeField] private float evasiveOrbitRange        = 8f;
    [SerializeField] private float evasiveDashRange         = 2f;

    [Header("Shared Settings")]
    [SerializeField] private float moveSpeed    = 5f;
    [SerializeField] private float attackRange  = 2.5f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackCooldown = 0.5f;

    private CharacterController controller;
    private PlayerTracker       playerTracker;
    private PlayerTrackerLLM    playerTrackerLLM;
    private BossHealth          bossHealth;
    private PlayerHealth        playerHealth;
    private Transform           bossTransform;

    private float attackTimer    = 0f;
    private float dodgeTimer     = 0f;
    private float lastAttackTime = -999f;

    //Variation for some randomness
    private float attackIntervalVariation = 1f;
    private float orbitDirection          = 1f; // 1 = clockwise, -1 = counter-clockwise

    //Defensive state machine
    private enum DefensiveState { Maintaining, AttackRun, Retreating }
    private DefensiveState defensiveState = DefensiveState.Maintaining;

    //Evasive state machine
    private enum EvasiveState { Orbiting, DashingIn, Retreating }
    private EvasiveState evasiveState = EvasiveState.Orbiting;

    void Start()
    {
        controller       = GetComponent<CharacterController>();
        playerTracker    = GetComponent<PlayerTracker>();
        playerTrackerLLM = GetComponent<PlayerTrackerLLM>();
        playerHealth     = GetComponent<PlayerHealth>();

        GameObject bossObj = GameObject.FindWithTag("Boss");
        if (bossObj != null)
        {
            bossTransform = bossObj.transform;
            bossHealth    = bossObj.GetComponent<BossHealth>();
        }
        else
        {
            Debug.LogError("ScriptedPlayer: Could not find Boss. Make sure the Boss has the 'Boss' tag.");
        }

        Randomise();
    }

    void Update()
    {
        if (playerHealth != null && playerHealth.IsDead()) return;
        if (bossTransform == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.FightActive) return;

        switch (currentPlaystyle)
        {
            case Playstyle.Aggressive: RunAggressive(); break;
            case Playstyle.Defensive:  RunDefensive();  break;
            case Playstyle.Evasive:    RunEvasive();    break;
        }

        HandleDodge();
        ApplyGravity();
    }

   
    //Playstyle behaviours
  
    //Aggressive
    private void RunAggressive()
    {
        float dist = GetDistanceToBoss();

        if (dist > aggressiveChaseDistance)
            MoveToward(bossTransform.position);

        attackTimer += Time.deltaTime;
        float interval = aggressiveAttackInterval * attackIntervalVariation;
        if (attackTimer >= interval)
        {
            attackTimer = 0f;
            TryAttack();
        }
    }

    //Defensive
    private void RunDefensive()
    {
        float dist     = GetDistanceToBoss();
        float interval = defensiveAttackInterval * attackIntervalVariation;

        switch (defensiveState)
        {
            case DefensiveState.Maintaining:
                MaintainDistance(dist);

                attackTimer += Time.deltaTime;
                if (attackTimer >= interval)
                {
                    attackTimer    = 0f;
                    defensiveState = DefensiveState.AttackRun;
                }
                break;

            case DefensiveState.AttackRun:
                //Dash toward boss until within attack range, then attack
                if (dist > defensiveAttackRunRange)
                    MoveToward(bossTransform.position);
                else
                {
                    TryAttack();
                    defensiveState = DefensiveState.Retreating;
                }
                break;

            case DefensiveState.Retreating:
                //Move back to preferred range after attacking
                if (dist < defensivePreferredRange - 1f)
                    MaintainDistance(dist);
                else
                    defensiveState = DefensiveState.Maintaining;
                break;
        }
    }

    //Keep distance from boss
    private void MaintainDistance(float dist)
    {
        if (dist < defensivePreferredRange - 1f)
        {
            // Too close — Run
            //Back away direction
            Vector3 awayDir = (transform.position - bossTransform.position).normalized;
            awayDir.y = 0f;

            //Side direction, to try to avoid corners
            Vector3 sideDir = Vector3.Cross(awayDir, Vector3.up).normalized * orbitDirection;

            //Combining directions
            Vector3 kiteDir = (awayDir * 0.7f + sideDir * 0.3f).normalized;

            controller.Move(kiteDir * defensiveKiteSpeed * Time.deltaTime);
            FaceBoss();
        }
        else if (dist > defensivePreferredRange + 1f)
        {
            
            MoveToward(bossTransform.position);
        }
        else
        {
            FaceBoss();
        }
    }

    //Evasive
    private void RunEvasive()
    {
        float dist     = GetDistanceToBoss();
        float interval = evasiveAttackInterval * attackIntervalVariation;

        switch (evasiveState)
        {
            case EvasiveState.Orbiting:
                //Try to move around boss in a circle
                if (dist < evasiveOrbitRange - 0.5f)
                {
                    // Too close 
                    Vector3 awayDir = (transform.position - bossTransform.position).normalized;
                    awayDir.y = 0f;
                    Vector3 orbitPoint = bossTransform.position + awayDir * evasiveOrbitRange;
                    MoveToward(orbitPoint);
                }
                else if (dist > evasiveOrbitRange + 0.5f)
                {
                    MoveToward(bossTransform.position);
                }
                else
                {
                    //Move in a circle around the boss
                    Vector3 toBoss = (bossTransform.position - transform.position).normalized;
                    toBoss.y = 0f;
                    Vector3 tangent = Vector3.Cross(toBoss, Vector3.up).normalized * orbitDirection;

                    controller.Move(tangent * moveSpeed * Time.deltaTime);
                    FaceBoss();
                }

                attackTimer += Time.deltaTime;
                if (attackTimer >= interval)
                {
                    attackTimer  = 0f;
                    evasiveState = EvasiveState.DashingIn;
                }
                break;

            case EvasiveState.DashingIn:
                //Dash straight toward boss until within attack range
                if (dist > evasiveDashRange)
                    MoveToward(bossTransform.position);
                else
                {
                    TryAttack();
                    evasiveState = EvasiveState.Retreating;
                }
                break;

            case EvasiveState.Retreating:
                //Run back to orbit
                evasiveState = EvasiveState.Orbiting;
                break;
        }
    }


    //Shared actions
    private void HandleDodge()
    {
        dodgeTimer += Time.deltaTime;
        if (dodgeTimer < 1f) return;
        dodgeTimer = 0f;

        float dodgeChance = 0f;
        switch (currentPlaystyle)
        {
            case Playstyle.Aggressive: dodgeChance = aggressiveDodgeChance; break;
            case Playstyle.Defensive:  dodgeChance = defensiveDodgeChance;  break;
            case Playstyle.Evasive:    dodgeChance = evasiveDodgeChance;    break;
        }

        if (Random.value < dodgeChance)
        {
            if (playerTracker != null)    playerTracker.RecordDodge();
            if (playerTrackerLLM != null) playerTrackerLLM.RecordDodge();

            Vector3 dodgeDir;

            if (currentPlaystyle == Playstyle.Defensive)
            {
                //Defensive dodges away from the boss
                dodgeDir = (transform.position - bossTransform.position).normalized;
            }
            else
            {
                //Other playstyles dodge in a random direction
                dodgeDir = Random.insideUnitSphere;
            }

            dodgeDir.y = 0f;
            dodgeDir.Normalize();
            controller.Move(dodgeDir * moveSpeed * 0.2f);
        }
    }

    private void TryAttack()
    {
        if (Time.time - lastAttackTime < attackCooldown) return;
        lastAttackTime = Time.time;

        if (playerTracker != null)    playerTracker.RecordAttack();
        if (playerTrackerLLM != null) playerTrackerLLM.RecordAttack();

        if (bossHealth != null)
        {
            float dist = GetDistanceToBoss();
            if (dist <= attackRange)
            {
                bossHealth.TakeDamage(attackDamage);
                Debug.Log("ScriptedPlayer [" + currentPlaystyle + "]: hit boss for " + attackDamage);
            }
        }
    }

    //Movement
    private void MoveToward(Vector3 target)
    {
        Vector3 dir = (target - transform.position).normalized;
        dir.y = 0f;
        if (dir == Vector3.zero) return;
        controller.Move(dir * moveSpeed * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(dir);
    }

    private void FaceBoss()
    {
        Vector3 dir = (bossTransform.position - transform.position).normalized;
        dir.y = 0f;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    private void ApplyGravity()
    {
        if (!controller.isGrounded)
            controller.Move(Vector3.down * 9.81f * Time.deltaTime);
    }

    private float GetDistanceToBoss()
    {
        if (bossTransform == null) return 999f;
        return Vector3.Distance(transform.position, bossTransform.position);
    }


    //Called by GameManager to reset player position between runs
    public void ResetPosition(Vector3 spawnPos)
    {
        controller.enabled = false;
        transform.position = spawnPos;
        controller.enabled = true;
    }

 
    //Called by SimRunner between runs
    public void Randomise()
    {
        attackIntervalVariation = Random.Range(0.8f, 1.2f);
        orbitDirection          = Random.value > 0.5f ? 1f : -1f;

        attackTimer    = 0f;
        dodgeTimer     = 0f;
        lastAttackTime = -999f;

        defensiveState = DefensiveState.Maintaining;
        evasiveState   = EvasiveState.Orbiting;

        Debug.Log("ScriptedPlayer: Randomised — intervalVariation=" + attackIntervalVariation.ToString("F2") + " orbitDir=" + orbitDirection);
    }

    public void SetPlaystyle(Playstyle playstyle)
    {
        currentPlaystyle = playstyle;
        attackTimer      = 0f;
        dodgeTimer       = 0f;
        defensiveState   = DefensiveState.Maintaining;
        evasiveState     = EvasiveState.Orbiting;
        Debug.Log("ScriptedPlayer: Playstyle set to " + playstyle);
    }
}
