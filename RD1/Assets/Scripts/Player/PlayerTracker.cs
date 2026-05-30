using UnityEngine;
using System.Collections.Generic;

//Tracks player for Behaviour Tree uses sliding window 
public class PlayerTracker : MonoBehaviour
{
    private const float AGGRESSIVE_ATTACK_RATE      = 0.3f;
    private const float AGGRESSIVE_CLOSE_RANGE_PCT  = 60f;
    private const int   AGGRESSIVE_ATTACK_THRESHOLD = 8;
    private const int   AGGRESSIVE_MAX_DODGES       = 6;  // more than this = too evasive to be aggressive
    private const int   EVASIVE_DODGE_THRESHOLD     = 6;
    private const float EVASIVE_CLOSE_RANGE_PCT     = 40f;
    private const float DEFENSIVE_ATTACK_RATE       = 0.15f;
    private const float DEFENSIVE_CLOSE_RANGE_PCT   = 40f;
    private const float CLOSE_RANGE_DISTANCE        = 5f;
    private const float DISTANCE_SAMPLE_RATE        = 0.1f;
    private const float WINDOW_DURATION             = 30f;

    // Whole-fight totals — for logging/CSV only
    public int    AttackCount { get; private set; } = 0;
    public int    DodgeCount  { get; private set; } = 0;

    // Current classification values
    public string CurrentPlaystyle  { get; private set; } = "Unclassified";
    public float  CloseRangePct     { get; private set; } = 0f;
    public float  AttackRate        { get; private set; } = 0f;
    public int    WindowAttackCount { get; private set; } = 0;
    public int    WindowDodgeCount  { get; private set; } = 0;

    // Timestamped event queues — old events are removed as they fall outside the window
    private Queue<float> attackTimestamps = new Queue<float>();
    private Queue<float> dodgeTimestamps  = new Queue<float>();

    // Distance samples within the sliding window
    private Queue<bool> distanceSamples = new Queue<bool>(); // true = close range
    private float sampleTimer = 0f;

    private Transform boss;

    void Start()
    {
        GameObject bossObj = GameObject.FindWithTag("Boss");
        if (bossObj != null)
            boss = bossObj.transform;
    }

    void Update()
    {
        SampleDistance();
        PruneOldEvents();
        ClassifyPlaystyle();
    }

    public void RecordAttack()
    {
        AttackCount++;
        attackTimestamps.Enqueue(Time.time);
    }

    public void RecordDodge()
    {
        DodgeCount++;
        dodgeTimestamps.Enqueue(Time.time);
    }

    public void SetBossReference(Transform bossTransform)
    {
        boss = bossTransform;
    }

    private void SampleDistance()
    {
        sampleTimer += Time.deltaTime;

        if (sampleTimer < DISTANCE_SAMPLE_RATE)
            return;

        sampleTimer = 0f;

        if (boss == null)
            return;

        float dist = Vector3.Distance(transform.position, boss.position);
        distanceSamples.Enqueue(dist <= CLOSE_RANGE_DISTANCE);
    }

    // Remove events that are older than the window duration
    private void PruneOldEvents()
    {
        float cutoff = Time.time - WINDOW_DURATION;

        while (attackTimestamps.Count > 0 && attackTimestamps.Peek() < cutoff)
            attackTimestamps.Dequeue();

        while (dodgeTimestamps.Count > 0 && dodgeTimestamps.Peek() < cutoff)
            dodgeTimestamps.Dequeue();

        // Keep only the last 300 distance samples (30s at 0.1s intervals)
        int maxSamples = (int)(WINDOW_DURATION / DISTANCE_SAMPLE_RATE);
        while (distanceSamples.Count > maxSamples)
            distanceSamples.Dequeue();

        // Update window counts from current queue state
        WindowAttackCount = attackTimestamps.Count;
        WindowDodgeCount  = dodgeTimestamps.Count;

        // Update close range percentage from current distance samples
        if (distanceSamples.Count > 0)
        {
            int closeSamples = 0;
            foreach (bool isClose in distanceSamples)
            {
                if (isClose) closeSamples++;
            }
            CloseRangePct = ((float)closeSamples / distanceSamples.Count) * 100f;
        }
    }

    private void ClassifyPlaystyle()
    {
        float windowDuration = Mathf.Min(Time.time, WINDOW_DURATION);
        AttackRate = WindowAttackCount / Mathf.Max(windowDuration, 0.1f);

        // Aggressive: high attack count and rate, close range, low dodges
        if (WindowAttackCount > AGGRESSIVE_ATTACK_THRESHOLD && AttackRate > AGGRESSIVE_ATTACK_RATE && CloseRangePct > AGGRESSIVE_CLOSE_RANGE_PCT && WindowDodgeCount <= AGGRESSIVE_MAX_DODGES)
            CurrentPlaystyle = "Aggressive";
        // Evasive: high dodge count, stays close, high dodges
        else if (WindowDodgeCount > EVASIVE_DODGE_THRESHOLD && CloseRangePct > EVASIVE_CLOSE_RANGE_PCT)
            CurrentPlaystyle = "Evasive";
        // Defensive: low attack rate, stays far
        else if (AttackRate < DEFENSIVE_ATTACK_RATE && CloseRangePct < DEFENSIVE_CLOSE_RANGE_PCT)
            CurrentPlaystyle = "Defensive";
        // Doesn't clearly match any archetype
        else
            CurrentPlaystyle = "Unclassified";
    }

    public void ResetTracker()
    {
        AttackCount      = 0;
        DodgeCount       = 0;
        CloseRangePct    = 0f;
        AttackRate       = 0f;
        sampleTimer      = 0f;
        CurrentPlaystyle = "Unclassified";

        attackTimestamps.Clear();
        dodgeTimestamps.Clear();
        distanceSamples.Clear();
    }
}
