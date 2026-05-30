using System.Collections.Generic;
using UnityEngine;

// Builds the user prompt context from the last 3 snapshots of PlayerTrackerLLM data.
// Each snapshot stores raw behaviour numbers and what the LLM decided in response.
public class ContextManager : MonoBehaviour
{
    [SerializeField] private PlayerTrackerLLM playerTrackerLLM;

    public struct Snapshot
    {
        public int    AttackCount;
        public int    DodgeCount;
        public float  CloseRangePct;
        public string ActionTaken;       // what the LLM decided last window e.g. "ranged_attack"
        public string PlaystyleDetected; // what playstyle the LLM inferred last window
    }

    private readonly Queue<Snapshot> history = new Queue<Snapshot>();
    private const int MAX_HISTORY = 3;

    public void SetPlayerTrackerLLM(PlayerTrackerLLM tracker)
    {
        playerTrackerLLM = tracker;
    }

    // Called by BossAI_LLM just before each query to record the current window state.
    // actionTaken and playstyleDetected come from the previous LLM response.
    public void CaptureSnapshot(string actionTaken, string playstyleDetected)
    {
        if (playerTrackerLLM == null) return;

        var snap = new Snapshot
        {
            AttackCount       = playerTrackerLLM.AttackCount,
            DodgeCount        = playerTrackerLLM.DodgeCount,
            CloseRangePct     = playerTrackerLLM.CloseRangePct,
            ActionTaken       = actionTaken,
            PlaystyleDetected = playstyleDetected
        };

        if (history.Count >= MAX_HISTORY)
            history.Dequeue();

        history.Enqueue(snap);
    }

    // Builds the plain English context string passed as the user prompt.
    public string BuildContext()
    {
        if (playerTrackerLLM == null)
            return "No player data available.";

        var snaps = new List<Snapshot>(history);

        var sb = new System.Text.StringBuilder();

        if (snaps.Count == 0)
        {
            // First query — no history yet, just describe current state
            sb.AppendLine("This is the first observation of the fight.");
            sb.AppendLine($"In the last 30 seconds: the player attacked {playerTrackerLLM.AttackCount} times, " +
                          $"dodged {playerTrackerLLM.DodgeCount} times, " +
                          $"and was within close range {playerTrackerLLM.CloseRangePct:F0}% of the time.");
        }
        else
        {
            string[] labels = snaps.Count == 1
                ? new[] { "One window ago" }
                : snaps.Count == 2
                    ? new[] { "Two windows ago", "One window ago" }
                    : new[] { "Three windows ago", "Two windows ago", "One window ago" };

            sb.AppendLine("Here is how the player has behaved across recent observations:");
            sb.AppendLine();

            for (int i = 0; i < snaps.Count; i++)
            {
                var s = snaps[i];
                sb.AppendLine($"{labels[i]}: {s.AttackCount} attacks, {s.DodgeCount} dodges, " +
                              $"close range {s.CloseRangePct:F0}% of the time. " +
                              $"You identified this as {s.PlaystyleDetected} and responded with {s.ActionTaken}.");
            }

            sb.AppendLine();
            sb.AppendLine($"Current window: the player attacked {playerTrackerLLM.AttackCount} times, " +
                          $"dodged {playerTrackerLLM.DodgeCount} times, " +
                          $"and was within close range {playerTrackerLLM.CloseRangePct:F0}% of the time.");
        }

        return sb.ToString();
    }

    public void ResetHistory()
    {
        history.Clear();
    }
}
