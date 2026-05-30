using AleM.BehaviourTrees;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BossActions))]
[RequireComponent(typeof(BossHealth))]
public class BossAI_BT : BTAgent
{
    // How often the tree ticks. Matches the LLM query interval for a fair comparison.
    private const float TREE_TICK_INTERVAL = 5f;

    // Distance thresholds
    private const float VERY_CLOSE_RANGE    = 2.5f; // too close — dodge back
    private const float RANGED_ATTACK_RANGE = 7f;   // far enough — use ranged attack

    private BossActions bossActions;
    private BossHealth bossHealth;
    private PlayerTracker playerTracker;
    private Transform playerTransform;

    // Tracks the last active branch so we can count behaviour changes.
    private string lastPlaystyle = "";

    // Running total of branch switches this fight. SimLogger reads this at fight end.
    public int BehaviourChangeCount { get; private set; } = 0;

    protected override void Start()
    {
        bossActions = GetComponent<BossActions>();
        bossHealth  = GetComponent<BossHealth>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerTracker   = playerObj.GetComponent<PlayerTracker>();
        }
        else
        {
            Debug.LogError("BossAI_BT: Could not find Player. Make sure the Player GameObject has the 'Player' tag.");
        }

        // Call base Start() last — it validates the tree container and starts Behave().
        base.Start();
    }

    // Override Behave() to use a fixed tick interval and stop when the boss is dead.
    protected override IEnumerator Behave()
    {
        WaitForSeconds wait = new WaitForSeconds(TREE_TICK_INTERVAL);

        while (true)
        {
            if (bossHealth != null && bossHealth.IsDead())
                yield break;

            treeStatus = tree.Process();

            yield return wait;
        }
    }

    //Behaviour Node Methods
    public NodeBT.Status IsAggressive()
    {
        if (playerTracker == null) return NodeBT.Status.FAILURE;
        return playerTracker.CurrentPlaystyle == "Aggressive"
            ? NodeBT.Status.SUCCESS
            : NodeBT.Status.FAILURE;
    }

    //Defensive and Unclassified both use defensive counter-strategy.
    public NodeBT.Status IsDefensive()
    {
        if (playerTracker == null) return NodeBT.Status.FAILURE;
        return (playerTracker.CurrentPlaystyle == "Defensive" || playerTracker.CurrentPlaystyle == "Unclassified")
            ? NodeBT.Status.SUCCESS
            : NodeBT.Status.FAILURE;
    }

    public NodeBT.Status IsEvasive()
    {
        if (playerTracker == null) return NodeBT.Status.FAILURE;
        return playerTracker.CurrentPlaystyle == "Evasive"
            ? NodeBT.Status.SUCCESS
            : NodeBT.Status.FAILURE;
    }

  
    //Action nodes
    //Aggressive player
    public NodeBT.Status CounterAggressive()
    {
        LogBehaviourChange("Aggressive");

        if (bossActions.IsActing()) return NodeBT.Status.RUNNING;

        float dist = GetDistanceToPlayer();

        if (dist <= VERY_CLOSE_RANGE)
        {
            //Very close: dodge back to create space.
            bossActions.ExecuteAction(BossAction.DodgeBack);
            Debug.Log("BossAI_BT [Aggressive]: DodgeBack (dist=" + dist.ToString("F1") + ")");
        }
        else
        {
            //Mid range: punish with heavy attack.
            bossActions.ExecuteAction(BossAction.HeavyAttack);
            Debug.Log("BossAI_BT [Aggressive]: HeavyAttack (dist=" + dist.ToString("F1") + ")");
        }

        return NodeBT.Status.SUCCESS;
    }

    //Defensive player

    public NodeBT.Status CounterDefensive()
    {
        LogBehaviourChange("Defensive");

        if (bossActions.IsActing()) return NodeBT.Status.RUNNING;

        float dist = GetDistanceToPlayer();

        if (dist > RANGED_ATTACK_RANGE)
        {
            //Far: ranged attack.
            bossActions.ExecuteAction(BossAction.RangedAttack);
            Debug.Log("BossAI_BT [Defensive]: RangedAttack (dist=" + dist.ToString("F1") + ")");
        }
        else
        {
            //Close: shield bash 
            bossActions.ExecuteAction(BossAction.ShieldBash);
            Debug.Log("BossAI_BT [Defensive]: ShieldBash (dist=" + dist.ToString("F1") + ")");
        }

        return NodeBT.Status.SUCCESS;
    }

    //Evasive player
    public NodeBT.Status CounterEvasive()
    {
        LogBehaviourChange("Evasive");

        if (bossActions.IsActing()) return NodeBT.Status.RUNNING;

        float dist = GetDistanceToPlayer();

        if (dist > RANGED_ATTACK_RANGE)
        {
            //Far: ranged attack to pressure them.
            bossActions.ExecuteAction(BossAction.RangedAttack);
            Debug.Log("BossAI_BT [Evasive]: RangedAttack (dist=" + dist.ToString("F1") + ")");
        }
        else
        {
            //Close: AoE slam to punish their movement.
            bossActions.ExecuteAction(BossAction.AoeSlam);
            Debug.Log("BossAI_BT [Evasive]: AoeSlam (dist=" + dist.ToString("F1") + ")");
        }

        return NodeBT.Status.SUCCESS;
    }


    // Helpers
    private float GetDistanceToPlayer()
    {
        return Vector3.Distance(transform.position, playerTransform.position);
    }

    private void LogBehaviourChange(string currentPlaystyle)
    {
        if (currentPlaystyle == lastPlaystyle) return;

        if (lastPlaystyle != "")
        {
            BehaviourChangeCount++;
            Debug.Log("BossAI_BT: Branch changed from " + lastPlaystyle + " to " + currentPlaystyle + " (total changes: " + BehaviourChangeCount + ")");
        }

        lastPlaystyle = currentPlaystyle;
    }

    // Called by GameManager between simulation runs.
    public void ResetAI()
    {
        BehaviourChangeCount = 0;
        lastPlaystyle        = "";
    }
}
