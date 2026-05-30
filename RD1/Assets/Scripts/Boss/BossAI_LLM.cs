using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using HardCodeDev.SimpleOllamaUnity;

//LLM-driven boss AI. Queries Ollama on a coroutine timer
//A single Ollama client is created per fight so the LLM retains conversation history, building more context of the fight over time.
public class BossAI_LLM : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossActions      bossActions;
    [SerializeField] private BossHealth       bossHealth;
    [SerializeField] private ContextManager   contextManager;
    [SerializeField] private PromptGenerator  promptGenerator;
    [SerializeField] private ResponseProcessor responseProcessor;

    [Header("Settings")]
    [SerializeField] private float  queryInterval = 7f;
    [SerializeField] private string ollamaModel   = "llama3.1:8b";
    [SerializeField] private string ollamaUri     = "http://localhost:11434";

    //Latency tracking — read by SimLogger at fight end
    public float LastLatencyMs    { get; private set; }
    public float AverageLatencyMs { get { return queryCount > 0 ? totalLatencyMs / queryCount : 0f; } }

    //Behaviour change tracking — read by SimLogger at fight end
    public int BehaviourChangeCount { get; private set; } = 0;

    //Query tracking — read by SimLogger at fight end
    public int NumQueries    { get; private set; } = 0;
    public int ParseFailures { get; private set; } = 0;

    //Exposed for PlaystyleDebugUI_LLM
    public string LastDetectedPlaystyle { get; private set; } = "Waiting...";
    public string LastActionTaken       { get; private set; } = "Waiting...";
    public string LastReason            { get; private set; } = "Waiting...";

    private float  totalLatencyMs  = 0f;
    private int    queryCount      = 0;
    private bool   fighting        = false;
    private Ollama ollamaClient    = null;

    //Tracks the last response so ContextManager can record what was decided
    private string lastActionTaken       = "none";
    private string lastPlaystyleDetected = "none";
    private string lastPlaystyle         = "";

    void OnEnable()
    {
        GameManager.OnFightStart += HandleFightStart;
        GameManager.OnFightEnd   += HandleFightEnd;
    }

    void OnDisable()
    {
        GameManager.OnFightStart -= HandleFightStart;
        GameManager.OnFightEnd   -= HandleFightEnd;
    }

    private void HandleFightStart()
    {
        fighting       = true;
        totalLatencyMs = 0f;
        queryCount     = 0;

        //Create a single client for the whole fight — retains conversation history
        var config   = new OllamaConfig(ollamaModel, systemPrompt: promptGenerator.GetSystemPrompt(), uri: ollamaUri);
        ollamaClient = new Ollama(config);

        StartCoroutine(LLMLoop());
    }

    private void HandleFightEnd()
    {
        fighting     = false;
        ollamaClient = null;
        StopAllCoroutines();
    }

    public void ResetAI()
    {
        fighting             = false;
        totalLatencyMs       = 0f;
        queryCount           = 0;
        BehaviourChangeCount  = 0;
        NumQueries            = 0;
        ParseFailures         = 0;
        lastActionTaken       = "none";
        lastPlaystyleDetected = "none";
        lastPlaystyle         = "";
        LastDetectedPlaystyle = "Waiting...";
        LastActionTaken       = "Waiting...";
        LastReason            = "Waiting...";
        ollamaClient         = null;

        StopAllCoroutines();

        if (contextManager != null)
            contextManager.ResetHistory();
    }

    private IEnumerator LLMLoop()
    {
        while (fighting)
        {
            yield return new WaitForSeconds(queryInterval);

            if (!fighting) yield break;
            if (bossHealth != null && bossHealth.IsDead()) yield break;

            yield return StartCoroutine(QueryOllama());
        }
    }

    private IEnumerator QueryOllama()
    {
        //Capture the current window state before building the prompt
        contextManager.CaptureSnapshot(lastActionTaken, lastPlaystyleDetected);
        string context    = contextManager.BuildContext();
        string userPrompt = promptGenerator.BuildUserPrompt(context);

        float startTime = Time.realtimeSinceStartup;

        Task<string> task = null;

        try
        {
            var request = new OllamaRequest(userPrompt, clearThinking: false);
            task = ollamaClient.SendMessage(request);
        }
        catch (System.Exception e)
        {
            Debug.Log("BossAI_LLM: Ollama request failed to start: " + e.Message + " — falling back to HeavyAttack");
            bossActions.ExecuteAction(BossAction.HeavyAttack);
            yield break;
        }

        //Wait for the async task to complete without blocking the main thread
        while (!task.IsCompleted)
            yield return null;

        float latencyMs  = (Time.realtimeSinceStartup - startTime) * 1000f;
        LastLatencyMs    = latencyMs;
        totalLatencyMs  += latencyMs;
        queryCount++;
        NumQueries++;

        if (task.IsFaulted)
        {
            Debug.Log("BossAI_LLM: Ollama query faulted: " +
                      task.Exception?.InnerException?.Message +
                      " — falling back to HeavyAttack");
            bossActions.ExecuteAction(BossAction.HeavyAttack);
            yield break;
        }

        string rawResponse = task.Result;

        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            Debug.Log("BossAI_LLM: Empty response from Ollama — falling back to HeavyAttack");
            bossActions.ExecuteAction(BossAction.HeavyAttack);
            yield break;
        }

        var result = responseProcessor.Parse(rawResponse);
        if (!result.Succeeded) ParseFailures++;

        //Store for next snapshot
        lastActionTaken       = result.Action.ToString().ToLower();
        lastPlaystyleDetected = result.DetectedPlaystyle;

        //Expose for debug UI
        LastDetectedPlaystyle = result.DetectedPlaystyle;
        LastActionTaken       = result.Action.ToString();
        LastReason            = result.Reason;

        //Track behaviour changes
        if (result.DetectedPlaystyle != lastPlaystyle && lastPlaystyle != "")
        {
            BehaviourChangeCount++;
            Debug.Log("BossAI_LLM: Playstyle changed from " + lastPlaystyle +
                      " to " + result.DetectedPlaystyle +
                      " (total changes: " + BehaviourChangeCount + ")");
        }
        lastPlaystyle = result.DetectedPlaystyle;

        Debug.Log("BossAI_LLM: Action=" + result.Action +
                  " | Playstyle=" + result.DetectedPlaystyle +
                  " | Reason=" + result.Reason +
                  " | Latency=" + latencyMs.ToString("F0") + "ms");

        bossActions.ExecuteAction(result.Action);
    }
}
