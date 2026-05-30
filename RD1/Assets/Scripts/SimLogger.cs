using System.IO;
using UnityEngine;

//SimLogger, To output results to a CSV for later use
public class SimLogger : MonoBehaviour
{
    public enum AISystem { BT, LLM_8b, LLM_Gemma}

    [Header("Settings")]
    [SerializeField] public AISystem aiSystem = AISystem.BT;

    private string filePath;
    private int    runNumber = 0;

    private const string Headers =
        "run,ai_system,playstyle,winner,fight_duration,player_health_remaining," +
        "boss_health_remaining,behaviour_changes,num_llm_queries,avg_llm_latency_ms," +
        "llm_detected_playstyle,playstyle_accuracy,llm_parse_failures,bt_detected_playstyle";

    void Start()
    {
        string fileName = "results_" + aiSystem.ToString() + ".csv";
        filePath = Path.Combine(Application.persistentDataPath, fileName);

        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, Headers + "\n");
            Debug.Log("SimLogger: Created " + filePath);
        }
        else
        {
            Debug.Log("SimLogger: Appending to existing file " + filePath);
        }
    }

    // Called by SimRunner at the end of each fight
    public void LogRun(
        string playstyle,
        bool   playerWon,
        float  fightDuration,
        float  playerHealthRemaining,
        float  bossHealthRemaining,
        int    behaviourChanges,
        int    numLlmQueries,
        float  avgLlmLatencyMs,
        string llmDetectedPlaystyle,
        int    llmParseFailures,
        string btDetectedPlaystyle)
    {
        runNumber++;

        string winner = playerWon ? "Player" : "Boss";

        // Playstyle accuracy works for both BT and LLM runs
        string detectedPlaystyle = aiSystem == AISystem.BT ? btDetectedPlaystyle : llmDetectedPlaystyle;
        string playstyleAccuracy = "";
        if (!string.IsNullOrEmpty(detectedPlaystyle))
        {
            playstyleAccuracy = detectedPlaystyle.Equals(playstyle,
                System.StringComparison.OrdinalIgnoreCase) ? "1" : "0";
        }

        float duration  = (float)System.Math.Round(fightDuration, 2);
        float pHealth   = (float)System.Math.Round(playerHealthRemaining, 2);
        float bHealth   = (float)System.Math.Round(bossHealthRemaining, 2);
        float latency   = (float)System.Math.Round(avgLlmLatencyMs, 2);
        string llmStyle = string.IsNullOrEmpty(llmDetectedPlaystyle) ? "" : llmDetectedPlaystyle;
        string btStyle  = string.IsNullOrEmpty(btDetectedPlaystyle)  ? "" : btDetectedPlaystyle;

        string row = string.Join(",",
            runNumber,
            aiSystem.ToString(),
            playstyle,
            winner,
            duration,
            pHealth,
            bHealth,
            behaviourChanges,
            numLlmQueries,
            latency,
            llmStyle,
            playstyleAccuracy,
            llmParseFailures,
            btStyle
        );

        File.AppendAllText(filePath, row + "\n");

        Debug.Log("SimLogger: Logged run " + runNumber +
                  " | " + aiSystem +
                  " | " + playstyle +
                  " | winner=" + winner +
                  " | duration=" + duration + "s" +
                  " | pHealth=" + pHealth +
                  " | bHealth=" + bHealth +
                  " | changes=" + behaviourChanges +
                  " | queries=" + numLlmQueries +
                  " | latency=" + latency + "ms" +
                  " | llmPlaystyle=" + llmStyle +
                  " | btPlaystyle=" + btStyle +
                  " | accuracy=" + playstyleAccuracy +
                  " | parseFailures=" + llmParseFailures);
    }

    public string GetFilePath()
    {
        return filePath;
    }

    public void ResetRunNumber()
    {
        runNumber = 0;
    }
}
