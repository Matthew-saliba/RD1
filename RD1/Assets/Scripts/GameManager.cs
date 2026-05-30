using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static event Action OnFightStart;
    public static event Action OnFightEnd;

    [Header("Scene References")]
    [SerializeField] private GameObject playerObject;
    [SerializeField] private GameObject bossObject;

    [Header("Spawn Points")]
    [SerializeField] private Transform playerSpawn;
    [SerializeField] private Transform bossSpawn;

    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;
    private PlayerAttack playerAttack;
    private PlayerTracker playerTracker;
    private PlayerTrackerLLM playerTrackerLLM;
    private ScriptedPlayer scriptedPlayer;
    private BossHealth bossHealth;
    private BossActions bossActions;
    private BossMovement bossMovement;
    private BossAI_BT bossAI_BT;
    private BossAI_LLM bossAI_LLM;

    public bool FightActive { get; private set; }

    //Singleton
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        ResolveReferences();
        WireUpReferences();
        SubscribeToEvents();
        StartFight();
    }

    //Checking for missing components 
    void ResolveReferences()
    {
        if (playerObject == null) { Debug.LogError("GameManager: playerObject not assigned."); return; }
        if (bossObject == null)   { Debug.LogError("GameManager: bossObject not assigned.");   return; }

        playerHealth     = playerObject.GetComponent<PlayerHealth>();
        playerMovement   = playerObject.GetComponent<PlayerMovement>();
        playerAttack     = playerObject.GetComponent<PlayerAttack>();
        playerTracker    = playerObject.GetComponent<PlayerTracker>();
        playerTrackerLLM = playerObject.GetComponent<PlayerTrackerLLM>();
        scriptedPlayer   = playerObject.GetComponent<ScriptedPlayer>();
        bossHealth       = bossObject.GetComponent<BossHealth>();
        bossActions      = bossObject.GetComponent<BossActions>();
        bossMovement     = bossObject.GetComponent<BossMovement>();
        bossAI_BT        = bossObject.GetComponent<BossAI_BT>();
        bossAI_LLM       = bossObject.GetComponent<BossAI_LLM>();

        if (playerHealth     == null) Debug.LogWarning("GameManager: PlayerHealth missing.");
        if (playerMovement   == null) Debug.LogWarning("GameManager: PlayerMovement missing.");
        if (playerAttack     == null) Debug.LogWarning("GameManager: PlayerAttack missing.");
        if (playerTracker    == null) Debug.LogWarning("GameManager: PlayerTracker missing.");
        if (playerTrackerLLM == null) Debug.LogWarning("GameManager: PlayerTrackerLLM missing.");
        if (bossHealth       == null) Debug.LogWarning("GameManager: BossHealth missing.");
        if (bossActions      == null) Debug.LogWarning("GameManager: BossActions missing.");
        if (bossMovement     == null) Debug.LogWarning("GameManager: BossMovement missing.");
        if (bossAI_BT        == null) Debug.LogWarning("GameManager: BossAI_BT missing — OK if using LLM mode.");
        if (bossAI_LLM       == null) Debug.LogWarning("GameManager: BossAI_LLM missing — OK if using BT mode.");
        if (scriptedPlayer   == null) Debug.LogWarning("GameManager: ScriptedPlayer missing — OK if using manual input.");
    }

    void WireUpReferences()
    {
        if (bossActions != null)
            bossActions.SetPlayerReference(playerObject.transform, playerHealth);

        if (bossMovement != null)
            bossMovement.SetPlayerReference(playerObject.transform);

        if (playerTracker != null)
            playerTracker.SetBossReference(bossObject.transform);

        if (playerTrackerLLM != null)
            playerTrackerLLM.SetBossReference(bossObject.transform);
    }

    //Event Handling
    void SubscribeToEvents()
    {
        if (playerHealth != null)
            playerHealth.OnPlayerDied += OnPlayerDied;

        if (bossHealth != null)
            bossHealth.OnBossDied += OnBossDied;
    }

    void UnsubscribeFromEvents()
    {
        if (playerHealth != null)
            playerHealth.OnPlayerDied -= OnPlayerDied;

        if (bossHealth != null)
            bossHealth.OnBossDied -= OnBossDied;
    }

    void StartFight()
    {
        FightActive = true;
        OnFightStart?.Invoke();
        Debug.Log("GameManager: Fight started.");
    }

    //Fight Ending
    void OnPlayerDied()
    {
        if (!FightActive) return;
        FightActive = false;
        OnFightEnd?.Invoke();
        Debug.Log("GameManager: Player died — boss wins.");
    }

    void OnBossDied()
    {
        if (!FightActive) return;
        FightActive = false;
        OnFightEnd?.Invoke();
        Debug.Log("GameManager: Boss died — player wins.");
    }

    public void Reset()
    {
        UnsubscribeFromEvents();

        if (playerHealth != null)     playerHealth.ResetHealth();
        if (bossHealth != null)       bossHealth.ResetHealth();
        if (playerTracker != null)    playerTracker.ResetTracker();
        if (playerTrackerLLM != null) playerTrackerLLM.ResetTracker();
        if (playerAttack != null)     playerAttack.ResetAttack();
        if (bossAI_BT != null)        bossAI_BT.ResetAI();
        if (bossAI_LLM != null)       bossAI_LLM.ResetAI();

        // Reset player position — use ScriptedPlayer if active, otherwise PlayerMovement
        if (playerSpawn != null)
        {
            if (scriptedPlayer != null && scriptedPlayer.enabled)
                scriptedPlayer.ResetPosition(playerSpawn.position);
            else if (playerMovement != null)
                playerMovement.ResetPosition(playerSpawn.position);
        }

        if (bossSpawn != null && bossObject != null)
            bossObject.transform.position = bossSpawn.position;

        SubscribeToEvents();
        StartFight();

        Debug.Log("GameManager: Reset complete.");
    }

    //Getters
    public PlayerHealth  GetPlayerHealth()  { return playerHealth; }
    public BossHealth    GetBossHealth()    { return bossHealth; }
    public PlayerTracker GetPlayerTracker() { return playerTracker; }
    public BossAI_BT     GetBossAI_BT()    { return bossAI_BT; }
    public BossAI_LLM    GetBossAI_LLM()   { return bossAI_LLM; }
}
