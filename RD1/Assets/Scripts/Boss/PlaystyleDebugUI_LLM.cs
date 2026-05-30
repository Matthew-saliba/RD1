using UnityEngine;
using TMPro;

// Debug UI for the LLM boss AI side.
public class PlaystyleDebugUI_LLM : MonoBehaviour
{
    [Header("Behaviour Data")]
    [SerializeField] private TextMeshProUGUI attackCountText;
    [SerializeField] private TextMeshProUGUI dodgeCountText;
    [SerializeField] private TextMeshProUGUI closeRangePctText;

    [Header("LLM Decision")]
    [SerializeField] private TextMeshProUGUI detectedPlaystyleText;
    [SerializeField] private TextMeshProUGUI lastActionText;
    [SerializeField] private TextMeshProUGUI lastReasonText;
    [SerializeField] private TextMeshProUGUI lastLatencyText;

    private PlayerTrackerLLM playerTrackerLLM;
    private BossAI_LLM bossAI_LLM;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
            playerTrackerLLM = player.GetComponent<PlayerTrackerLLM>();
        else
            Debug.LogWarning("PlaystyleDebugUI_LLM: Could not find Player.");

        GameObject boss = GameObject.FindWithTag("Boss");
        if (boss != null)
            bossAI_LLM = boss.GetComponent<BossAI_LLM>();
        else
            Debug.LogWarning("PlaystyleDebugUI_LLM: Could not find Boss.");
    }

    void Update()
    {
        if (playerTrackerLLM != null)
        {
            attackCountText.text   = "Attacks (30s): "    + playerTrackerLLM.AttackCount;
            dodgeCountText.text    = "Dodges (30s): "     + playerTrackerLLM.DodgeCount;
            closeRangePctText.text = "Close Range (30s): " + playerTrackerLLM.CloseRangePct.ToString("F1") + "%";
        }

        if (bossAI_LLM != null)
        {
            detectedPlaystyleText.text = "LLM Playstyle: "  + bossAI_LLM.LastDetectedPlaystyle;
            lastActionText.text        = "Last Action: "    + bossAI_LLM.LastActionTaken;
            lastReasonText.text        = "Reason: "         + bossAI_LLM.LastReason;
            lastLatencyText.text       = "Latency: "        + bossAI_LLM.LastLatencyMs.ToString("F0") + "ms";
        }
    }
}
