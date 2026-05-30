using UnityEngine;
using TMPro;

public class PlaystyleDebugUI : MonoBehaviour
{
    [Header("UI Text Fields")]
    [SerializeField] private TextMeshProUGUI playstyleText;
    [SerializeField] private TextMeshProUGUI attackCountText;
    [SerializeField] private TextMeshProUGUI dodgeCountText;
    [SerializeField] private TextMeshProUGUI closeRangePctText;
    [SerializeField] private TextMeshProUGUI attackRateText;

    private PlayerTracker playerTracker;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");

        if (player != null)
            playerTracker = player.GetComponent<PlayerTracker>();
        else
            Debug.LogWarning("PlaystyleDebugUI: Could not find Player.");
    }

    void Update()
    {
        if (playerTracker == null)
            return;

        playstyleText.text    = "Playstyle: "        + playerTracker.CurrentPlaystyle;
        attackCountText.text  = "Attacks (30s): "    + playerTracker.WindowAttackCount;
        dodgeCountText.text   = "Dodges (30s): "     + playerTracker.WindowDodgeCount;
        closeRangePctText.text = "Close Range (30s): " + playerTracker.CloseRangePct.ToString("F1") + "%";
        attackRateText.text   = "Attack Rate (30s): " + playerTracker.AttackRate.ToString("F2") + "/s";
    }
}
