using UnityEngine;

// Used by ContextManager, tracks the last 30 seconds of raw player behaviour only.
public class PlayerTrackerLLM : MonoBehaviour
{
    private const float CLOSE_RANGE_DISTANCE = 5f;
    private const float DISTANCE_SAMPLE_RATE = 0.1f;
    private const float SNAPSHOT_DURATION    = 30f;

    public int   AttackCount  { get; private set; } = 0;
    public int   DodgeCount   { get; private set; } = 0;
    public float CloseRangePct { get; private set; } = 0f;

    private int   totalDistanceSamples = 0;
    private int   closeSamples         = 0;
    private float sampleTimer          = 0f;
    private float snapshotTimer        = 0f;
    private GameObject boss;

    void Start()
    {
        boss = GameObject.FindWithTag("Boss");
    }

    void Update()
    {
        SampleDistance();
        UpdateSnapshot();
    }

    public void RecordAttack()
    {
        AttackCount++;
    }

    public void RecordDodge()
    {
        DodgeCount++;
    }

    public void SetBossReference(Transform bossTransform)
    {
        boss = bossTransform.gameObject;
    }

    private void SampleDistance()
    {
        sampleTimer += Time.deltaTime;

        if (sampleTimer < DISTANCE_SAMPLE_RATE)
            return;

        sampleTimer = 0f;

        if (boss == null)
            return;

        float dist = Vector3.Distance(transform.position, boss.transform.position);

        totalDistanceSamples++;

        if (dist <= CLOSE_RANGE_DISTANCE)
            closeSamples++;

        if (totalDistanceSamples > 0)
            CloseRangePct = ((float)closeSamples / totalDistanceSamples) * 100f;
    }

    private void UpdateSnapshot()
    {
        snapshotTimer += Time.deltaTime;

        if (snapshotTimer < SNAPSHOT_DURATION)
            return;

        // 30 seconds passed — reset counters for the next window
        ResetSnapshot();
    }

    private void ResetSnapshot()
    {
        AttackCount           = 0;
        DodgeCount            = 0;
        closeSamples          = 0;
        totalDistanceSamples  = 0;
        CloseRangePct         = 0f;
        snapshotTimer         = 0f;
        sampleTimer           = 0f;

        Debug.Log("PlayerTrackerLLM: snapshot reset. New window started.");
    }

    // Called by GameManager between simulation runs
    public void ResetTracker()
    {
        ResetSnapshot();
    }
}
