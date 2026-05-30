using System.Collections;
using UnityEngine;

// Runs a fixed number of fights for a single playstyle batch.
// Set runsPerPlaystyle and the playstyle on ScriptedPlayer in the inspector.
// When the batch is done, stop Unity, change the playstyle, and restart.
public class SimRunner : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int   runsPerPlaystyle = 50;
    [SerializeField] private float delayBetweenRuns = 2f;
    [SerializeField] private float maxFightDuration  = 300f;

    [Header("References")]
    [SerializeField] private ScriptedPlayer scriptedPlayer;
    [SerializeField] private SimLogger      simLogger;
    [SerializeField] private PlayerHealth   playerHealth;
    [SerializeField] private BossHealth     bossHealth;
    [SerializeField] private PlayerTracker  playerTracker; // for BT playstyle detection
    [SerializeField] private BossAI_BT      bossAI_BT;    // assign if running BT
    [SerializeField] private BossAI_LLM     bossAI_LLM;   // assign if running LLM

    private bool fightEnded    = false;
    private int  completedRuns = 0;

    void Start()
    {
        GameManager.OnFightEnd += OnFightEnded;

        Debug.Log("SimRunner: Starting batch — " + runsPerPlaystyle + " runs | Playstyle: " + scriptedPlayer.currentPlaystyle);

        StartCoroutine(RunBatch());
    }

    void OnDestroy()
    {
        GameManager.OnFightEnd -= OnFightEnded;
    }

    private void OnFightEnded()
    {
        fightEnded = true;
    }

    private IEnumerator RunBatch()
    {
        for (int i = 0; i < runsPerPlaystyle; i++)
        {
            Debug.Log("SimRunner: Starting run " + (i + 1) + " of " + runsPerPlaystyle);

            fightEnded = false;
            scriptedPlayer.Randomise();
            GameManager.Instance.Reset();

            // Wait for fight to end naturally or hit the cutoff
            float fightTimer = 0f;
            while (!fightEnded && fightTimer < maxFightDuration)
            {
                fightTimer += Time.deltaTime;
                yield return null;
            }

            if (!fightEnded)
            {
                Debug.Log("SimRunner: Fight cutoff reached at " + maxFightDuration + "s — ending fight.");
                GameManager.Instance.Reset();
            }

            // Collect data
            bool   playerWon             = bossHealth.IsDead();
            float  playerHealthRemaining = playerHealth.GetCurrentHealth();
            float  bossHealthRemaining   = bossHealth.GetCurrentHealth();
            int    behaviourChanges      = 0;
            int    numQueries            = 0;
            float  avgLatency            = 0f;
            string llmDetectedPlaystyle  = "";
            int    parseFailures         = 0;
            string btDetectedPlaystyle   = "";

            // Read BT playstyle from PlayerTracker at fight end
            if (playerTracker != null)
                btDetectedPlaystyle = playerTracker.CurrentPlaystyle;

            if (bossAI_BT != null)
                behaviourChanges = bossAI_BT.BehaviourChangeCount;

            if (bossAI_LLM != null)
            {
                behaviourChanges     = bossAI_LLM.BehaviourChangeCount;
                numQueries           = bossAI_LLM.NumQueries;
                avgLatency           = bossAI_LLM.AverageLatencyMs;
                llmDetectedPlaystyle = bossAI_LLM.LastDetectedPlaystyle;
                parseFailures        = bossAI_LLM.ParseFailures;
            }

            simLogger.LogRun(
                playstyle:             scriptedPlayer.currentPlaystyle.ToString(),
                playerWon:             playerWon,
                fightDuration:         fightTimer,
                playerHealthRemaining: playerHealthRemaining,
                bossHealthRemaining:   bossHealthRemaining,
                behaviourChanges:      behaviourChanges,
                numLlmQueries:         numQueries,
                avgLlmLatencyMs:       avgLatency,
                llmDetectedPlaystyle:  llmDetectedPlaystyle,
                llmParseFailures:      parseFailures,
                btDetectedPlaystyle:   btDetectedPlaystyle
            );

            completedRuns++;

            yield return new WaitForSeconds(delayBetweenRuns);
        }

        Debug.Log("SimRunner: Batch complete — " + completedRuns + " runs logged to " + simLogger.GetFilePath());
        Debug.Log("SimRunner: Stop Unity, change the playstyle in the inspector, and restart to run the next batch.");
    }
}
