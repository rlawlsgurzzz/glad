using UnityEngine;

public struct BattleResolution
{
    public bool WasResolved { get; private set; }
    public bool WasWin { get; private set; }
    public int PendingReward { get; private set; }
    public int DayAtResolution { get; private set; }

    public static BattleResolution Create(bool wasWin, int pendingReward, int dayAtResolution)
    {
        BattleResolution result = new BattleResolution();
        result.WasResolved = true;
        result.WasWin = wasWin;
        result.PendingReward = pendingReward;
        result.DayAtResolution = dayAtResolution;
        return result;
    }
}

[DisallowMultipleComponent]
public sealed class BattleManager : MonoBehaviour
{
    [SerializeField] private bool verboseLog = true;

    private SessionManager _sessionManager;
    private BalanceSO _balance;
    private bool _initialized;

    private bool _battlePanelOpen;
    private bool _resultOpen;
    private BattleResolution _lastResolution;

    public bool IsBattlePanelOpen => _battlePanelOpen;
    public bool IsResultOpen => _resultOpen;
    public BattleResolution LastResolution => _lastResolution;

    public void Initialize(SessionManager sessionManager, BalanceSO balance)
    {
        if (_initialized)
        {
            return;
        }

        _sessionManager = sessionManager;
        _balance = balance;

        if (_sessionManager == null)
        {
            Debug.LogError("[BattleManager] sessionManager is null.", this);
            return;
        }

        if (_balance == null)
        {
            Debug.LogError("[BattleManager] balance is null.", this);
            return;
        }

        _battlePanelOpen = false;
        _resultOpen = false;
        _lastResolution = default;

        _initialized = true;

        if (verboseLog)
        {
            Debug.Log("[BattleManager] Initialized.", this);
        }
    }

    public bool TryBeginBattle(out string failReason)
    {
        failReason = null;

        if (!_initialized)
        {
            failReason = "BattleManager가 아직 초기화되지 않음.";
            return false;
        }

        if (_resultOpen)
        {
            failReason = "전투 결과창이 아직 열려 있음.";
            return false;
        }

        if (_battlePanelOpen)
        {
            failReason = "이미 전투 패널이 열려 있음.";
            return false;
        }

        if (!_sessionManager.CanUseBattleToday())
        {
            failReason = "오늘 전투는 이미 사용됨.";
            return false;
        }

        _sessionManager.MarkBattleUsed();
        _sessionManager.ClearPendingBattleReward();

        _battlePanelOpen = true;
        _resultOpen = false;
        _lastResolution = default;

        if (verboseLog)
        {
            Debug.Log("[BattleManager] Battle begun. Today's battle was consumed immediately.", this);
        }

        return true;
    }

    public BattleResolution ResolveCurrentBattle()
    {
        if (!_initialized)
        {
            Debug.LogError("[BattleManager] ResolveCurrentBattle called before Initialize.", this);
            return default;
        }

        if (!_battlePanelOpen)
        {
            Debug.LogError("[BattleManager] ResolveCurrentBattle called while battle panel is not open.", this);
            return default;
        }

        bool wasWin = Random.value < 0.5f;
        int pendingReward = 0;

        if (wasWin)
        {
            pendingReward = Mathf.Max(0, _sessionManager.CurrentDay * GetRewardPerDay());
        }

        _sessionManager.SetPendingBattleReward(pendingReward);

        _battlePanelOpen = false;
        _resultOpen = true;
        _lastResolution = BattleResolution.Create(wasWin, pendingReward, _sessionManager.CurrentDay);

        if (verboseLog)
        {
            Debug.Log($"[BattleManager] Battle resolved. WasWin={wasWin}, PendingReward={pendingReward}", this);
        }

        return _lastResolution;
    }

    public void FinishResultFlow()
    {
        _battlePanelOpen = false;
        _resultOpen = false;
        _lastResolution = default;
        _sessionManager.ClearPendingBattleReward();

        if (verboseLog)
        {
            Debug.Log("[BattleManager] Result flow finished.", this);
        }
    }

    private int GetRewardPerDay()
    {
        return _balance != null ? Mathf.Max(0, _balance.battleVictoryRewardPerDay) : 100;
    }
}