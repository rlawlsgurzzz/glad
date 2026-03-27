using UnityEngine;

[DisallowMultipleComponent]
public sealed class MainFlowManager : MonoBehaviour
{
    private enum UiOwner
    {
        None = 0,
        Main = 1,
        Research = 2,
        Gladiator = 3,
        Market = 4
    }

    [Header("Scene Managers")]
    [SerializeField] private MainUIManager mainUIManager;
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private ResourceUIManager resourceUIManager;
    [SerializeField] private ResearchManager researchManager;
    [SerializeField] private ResearchUIManager researchUIManager;
    [SerializeField] private BattleManager battleManager;
    [SerializeField] private BattleUIManager battleUIManager;
    [SerializeField] private GladiatorManager gladiatorManager;
    [SerializeField] private GladiatorUIManager gladiatorUIManager;
    [SerializeField] private InventoryManager inventoryManager;
    [SerializeField] private MarketManager marketManager;
    [SerializeField] private MarketUIManager marketUIManager;
    [SerializeField] private RecruitFactory recruitFactory;
    [SerializeField] private EquipmentFactory equipmentFactory;

    [Header("Debug")]
    [SerializeField] private bool verboseLog = true;

    private SessionManager _sessionManager;
    private ContentDatabaseProvider _contentDatabaseProvider;
    private RandomManager _randomManager;
    private UiOwner _uiOwner = UiOwner.None;
    private bool _initialized;

    private void Start()
    {
        InitializeScene();
    }

    private void InitializeScene()
    {
        if (_initialized)
        {
            return;
        }

        _sessionManager = SessionManager.Instance;
        _contentDatabaseProvider = ContentDatabaseProvider.Instance;
        _randomManager = RandomManager.Instance;

        if (!ValidateDependencies())
        {
            return;
        }

        BalanceSO balance = _contentDatabaseProvider.Balance;

        recruitFactory.Initialize(_contentDatabaseProvider, _sessionManager, _randomManager);
        equipmentFactory.Initialize(_contentDatabaseProvider, _randomManager);
        inventoryManager.Initialize();
        gladiatorManager.Initialize(balance);
        marketManager.Initialize(recruitFactory, equipmentFactory, gladiatorManager, inventoryManager, resourceManager);
        marketManager.InitializeDay(_sessionManager.CurrentDay);

        resourceManager.Initialize(balance);
        gladiatorManager.GrantRandomStarterGladiator(_contentDatabaseProvider, _sessionManager);
        inventoryManager.GrantRandomStarterWeapons(_contentDatabaseProvider);
        researchManager.Initialize(_contentDatabaseProvider);
        battleManager.Initialize(_sessionManager, balance);

        resourceUIManager.Initialize(resourceManager);
        researchUIManager.Initialize(this, researchManager);
        gladiatorUIManager.Initialize(this, gladiatorManager, inventoryManager);
        battleUIManager.Initialize(this, battleManager);
        marketUIManager.Initialize(this, marketManager, resourceManager, gladiatorManager, inventoryManager);
        mainUIManager.Initialize(this, _sessionManager);

        _uiOwner = UiOwner.Main;
        ApplyUiState();

        _initialized = true;

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Main scene initialized.", this);
        }
    }

    private bool ValidateDependencies()
    {
        bool ok = true;

        if (_sessionManager == null)
        {
            Debug.LogError("[MainFlowManager] SessionManager.Instance is null. Boot Scene를 거치지 않았거나 DDOL 초기화가 안 된 상태임.", this);
            ok = false;
        }
        if (_randomManager == null)
        {
            Debug.LogError("[MainFlowManager] RandomManager.Instance is null. Boot Scene를 거치지 않았거나 DDOL 초기화가 안 된 상태임.", this);
            ok = false;
        }

        if (_contentDatabaseProvider == null)
        {
            Debug.LogError("[MainFlowManager] ContentDatabaseProvider.Instance is null. Boot Scene를 거치지 않았거나 DDOL 초기화가 안 된 상태임.", this);
            ok = false;
        }

        if (mainUIManager == null)
        {
            Debug.LogError("[MainFlowManager] mainUIManager is missing.", this);
            ok = false;
        }

        if (resourceManager == null)
        {
            Debug.LogError("[MainFlowManager] resourceManager is missing.", this);
            ok = false;
        }

        if (resourceUIManager == null)
        {
            Debug.LogError("[MainFlowManager] resourceUIManager is missing.", this);
            ok = false;
        }

        if (researchManager == null)
        {
            Debug.LogError("[MainFlowManager] researchManager is missing.", this);
            ok = false;
        }

        if (researchUIManager == null)
        {
            Debug.LogError("[MainFlowManager] researchUIManager is missing.", this);
            ok = false;
        }

        if (battleManager == null)
        {
            Debug.LogError("[MainFlowManager] battleManager is missing.", this);
            ok = false;
        }

        if (battleUIManager == null)
        {
            Debug.LogError("[MainFlowManager] battleUIManager is missing.", this);
            ok = false;
        }

        if (gladiatorManager == null)
        {
            Debug.LogError("[MainFlowManager] gladiatorManager is missing.", this);
            ok = false;
        }

        if (gladiatorUIManager == null)
        {
            Debug.LogError("[MainFlowManager] gladiatorUIManager is missing.", this);
            ok = false;
        }

        if (inventoryManager == null)
        {
            Debug.LogError("[MainFlowManager] inventoryManager is missing.", this);
            ok = false;
        }

        if (marketManager == null)
        {
            Debug.LogError("[MainFlowManager] marketManager is missing.", this);
            ok = false;
        }
        if (marketUIManager == null)
        {
            Debug.LogError("[MainFlowManager] marketUIManager is missing.", this);
            ok = false;
        }

        if (recruitFactory == null)
        {
            Debug.LogError("[MainFlowManager] recruitFactory is missing.", this);
            ok = false;
        }

        if (equipmentFactory == null)
        {
            Debug.LogError("[MainFlowManager] equipmentFactory is missing.", this);
            ok = false;
        }

        if (_contentDatabaseProvider != null && _contentDatabaseProvider.Balance == null)
        {
            Debug.LogError("[MainFlowManager] ContentDatabaseProvider.Balance is null.", this);
            ok = false;
        }

        return ok;
    }

    public void HandleGladiatorMenuRequested()
    {
        if (_uiOwner != UiOwner.Main)
        {
            return;
        }

        _uiOwner = UiOwner.Gladiator;
        gladiatorUIManager.OpenPanel();
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Gladiator panel opened.", this);
        }
    }

    public void HandleGladiatorBackRequested()
    {
        if (_uiOwner != UiOwner.Gladiator)
        {
            return;
        }

        gladiatorUIManager.ClosePanel();
        _uiOwner = UiOwner.Main;
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Gladiator panel closed. Main UI regained control.", this);
        }
    }

    public void HandleResearchMenuRequested()
    {
        if (_uiOwner != UiOwner.Main)
        {
            return;
        }

        _uiOwner = UiOwner.Research;
        researchUIManager.OpenPanel();
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Research panel opened.", this);
        }
    }

    public void HandleResearchBackRequested()
    {
        if (_uiOwner != UiOwner.Research)
        {
            return;
        }

        researchUIManager.ClosePanel();
        _uiOwner = UiOwner.Main;
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Research panel closed. Main UI regained control.", this);
        }
    }

    public void HandleBattleMenuRequested()
    {
        if (_uiOwner != UiOwner.Main)
        {
            return;
        }

        string failReason;
        if (!battleManager.TryBeginBattle(out failReason))
        {
            if (!string.IsNullOrEmpty(failReason))
            {
                Debug.LogWarning("[MainFlowManager] " + failReason, this);
            }

            ApplyUiState();
            return;
        }

        battleUIManager.OpenBattlePanel();
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Battle panel opened. Today's battle is now consumed.", this);
        }
    }

    public void HandleBattleConfirmRequested()
    {
        if (!battleManager.IsBattlePanelOpen)
        {
            return;
        }

        BattleResolution resolution = battleManager.ResolveCurrentBattle();
        battleUIManager.ShowResult(resolution);
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log($"[MainFlowManager] Battle resolved. Win={resolution.WasWin}, PendingReward={resolution.PendingReward}", this);
        }
    }

    public void HandleBattleResultNextRequested()
    {
        if (!battleManager.IsResultOpen)
        {
            return;
        }

        int paidGold = resourceManager.GrantPendingBattleReward(_sessionManager);

        if (paidGold > 0)
        {
            gladiatorManager.GrantVictoryXpToAllOwnedGladiators();
        }

        battleManager.FinishResultFlow();
        battleUIManager.CloseAll();

        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log($"[MainFlowManager] Battle result confirmed. PaidGold={paidGold}", this);
        }
    }

    public void HandleMissionMenuRequested()
    {
        if (_uiOwner != UiOwner.Main)
        {
            return;
        }

        Debug.Log("[MainFlowManager] 임무 메뉴는 아직 이번 단계 구현 범위 아님.", this);
    }

    public void HandleMarketMenuRequested()
    {
        if (_uiOwner != UiOwner.Main)
        {
            return;
        }

        _uiOwner = UiOwner.Market;
        marketUIManager.OpenMarketHome();
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Market panel opened.", this);
        }
    }

    public void HandleMarketBackRequested()
    {
        if (_uiOwner != UiOwner.Market)
        {
            return;
        }

        marketUIManager.CloseMarket();
        _uiOwner = UiOwner.Main;
        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log("[MainFlowManager] Market panel closed. Main UI regained control.", this);
        }
    }

    public void HandleEodRequested()
    {
        if (_uiOwner != UiOwner.Main)
        {
            return;
        }

        _sessionManager.AdvanceDay();
        marketManager.InitializeDay(_sessionManager.CurrentDay);

        ApplyUiState();

        if (verboseLog)
        {
            Debug.Log($"[MainFlowManager] EOD complete. CurrentDay={_sessionManager.CurrentDay}", this);
        }
    }

    private void ApplyUiState()
    {
        bool isMainOwner = _uiOwner == UiOwner.Main;
        bool canUseBattle = isMainOwner && _sessionManager != null && _sessionManager.CanUseBattleToday();

        mainUIManager.SetMainMenuInteractable(isMainOwner);
        mainUIManager.SetBattleButtonInteractable(canUseBattle);
        mainUIManager.SetEodButtonInteractable(isMainOwner);

        if (_sessionManager != null)
        {
            mainUIManager.RefreshDayText(_sessionManager.CurrentDay);
        }
    }
}