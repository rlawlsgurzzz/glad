using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GladiatorManager : MonoBehaviour
{
    [SerializeField] private bool verboseLog = true;

    private readonly List<OwnedGladiatorData> _ownedGladiators = new List<OwnedGladiatorData>();

    private BalanceSO _balance;
    private bool _initialized;
    private int _nextRuntimeId = 1;

    public IReadOnlyList<OwnedGladiatorData> OwnedGladiators => _ownedGladiators;

    public void Initialize(BalanceSO balance)
    {
        if (_initialized)
        {
            return;
        }

        _balance = balance;
        _ownedGladiators.Clear();
        _nextRuntimeId = 1;

        _initialized = true;

        if (verboseLog)
        {
            Debug.Log("[GladiatorManager] Initialized. Owned gladiator contract ready.", this);
        }
    }

    public int GetOwnedGladiatorCount()
    {
        return _ownedGladiators.Count;
    }

    public bool RemoveOwnedGladiator(OwnedGladiatorData gladiator)
    {
        if (!_initialized)
        {
            Debug.LogError("[GladiatorManager] RemoveOwnedGladiator called before Initialize.", this);
            return false;
        }

        if (gladiator == null)
        {
            Debug.LogError("[GladiatorManager] gladiator is null.", this);
            return false;
        }

        bool removed = _ownedGladiators.Remove(gladiator);

        if (!removed)
        {
            Debug.LogWarning(
                $"[GladiatorManager] RemoveOwnedGladiator failed. Name={gladiator.DisplayName}",
                this
            );
            return false;
        }

        if (verboseLog)
        {
            Debug.Log(
                $"[GladiatorManager] Gladiator removed. Name={gladiator.DisplayName}, RuntimeId={gladiator.RuntimeId}",
                this
            );
        }

        return true;
    }
    public bool AddPurchasedGladiatorFromMarketPreview(OwnedGladiatorData marketPreview)
    {
        if (!_initialized)
        {
            Debug.LogError("[GladiatorManager] AddPurchasedGladiatorFromMarketPreview called before Initialize.", this);
            return false;
        }

        if (marketPreview == null)
        {
            Debug.LogError("[GladiatorManager] marketPreview is null.", this);
            return false;
        }

        if (marketPreview.GladiatorClass == null)
        {
            Debug.LogError("[GladiatorManager] marketPreview.GladiatorClass is null.", this);
            return false;
        }

        OwnedGladiatorData purchased = new OwnedGladiatorData(
            _nextRuntimeId++,
            marketPreview.DisplayName,
            marketPreview.Level,
            marketPreview.Exp,
            marketPreview.Intelligence,
            marketPreview.Upkeep,
            marketPreview.GladiatorClass,
            marketPreview.Trait,
            marketPreview.Personality,
            marketPreview.EquippedPerk,
            marketPreview.EquippedWeapon
        );

        purchased.FinalHealthVariancePercent = marketPreview.FinalHealthVariancePercent;
        purchased.FinalAttackVariancePercent = marketPreview.FinalAttackVariancePercent;

        purchased.CachedMaxHealth = marketPreview.CachedMaxHealth;
        purchased.CurrentHealth = marketPreview.CachedMaxHealth;
        purchased.CachedAttack = marketPreview.CachedAttack;
        purchased.CachedAttackSpeed = marketPreview.CachedAttackSpeed;
        purchased.CachedMoveSpeed = marketPreview.CachedMoveSpeed;
        purchased.CachedAttackRange = marketPreview.CachedAttackRange;

        _ownedGladiators.Add(purchased);

        if (verboseLog)
        {
            Debug.Log(
                $"[GladiatorManager] Purchased gladiator added. " +
                $"Name={purchased.DisplayName}, Class={purchased.GladiatorClass.className}, " +
                $"Level={purchased.Level}, Int={purchased.Intelligence}",
                this
            );
        }

        return true;
    }

    public void GrantRandomStarterGladiator(ContentDatabaseProvider contentDatabaseProvider, SessionManager sessionManager)
    {
        if (!_initialized)
        {
            Debug.LogError("[GladiatorManager] GrantRandomStarterGladiator called before Initialize.", this);
            return;
        }

        if (contentDatabaseProvider == null)
        {
            Debug.LogError("[GladiatorManager] contentDatabaseProvider is null.", this);
            return;
        }

        if (sessionManager == null)
        {
            Debug.LogError("[GladiatorManager] sessionManager is null.", this);
            return;
        }

        if (_ownedGladiators.Count > 0)
        {
            if (verboseLog)
            {
                Debug.Log("[GladiatorManager] Starter grant skipped because owned gladiator list is already populated.", this);
            }

            return;
        }

        GladiatorClassSO gladiatorClass = PickRandomNonNull(contentDatabaseProvider.GladiatorClasses);
        TraitSO trait = PickRandomNonNull(contentDatabaseProvider.Traits);
        PersonalitySO personality = PickRandomNonNull(contentDatabaseProvider.Personalities);

        if (gladiatorClass == null)
        {
            Debug.LogError("[GladiatorManager] No valid GladiatorClassSO found for starter grant.", this);
            return;
        }

        if (trait == null)
        {
            Debug.LogError("[GladiatorManager] No valid TraitSO found for starter grant.", this);
            return;
        }

        if (personality == null)
        {
            Debug.LogError("[GladiatorManager] No valid PersonalitySO found for starter grant.", this);
            return;
        }

        string displayName = sessionManager.ConsumeNextClassName(gladiatorClass.className);

        int level = 1;
        int exp = 0;

        int intelligenceMin = _balance != null ? _balance.intelligenceMin : 50;
        int intelligenceMax = _balance != null ? _balance.intelligenceMax : 100;
        if (intelligenceMax < intelligenceMin)
        {
            intelligenceMax = intelligenceMin;
        }

        int intelligence = Random.Range(intelligenceMin, intelligenceMax + 1);
        int upkeepPerLevel = _balance != null ? _balance.upkeepPerLevel : 10;
        int upkeep = Mathf.Max(0, upkeepPerLevel * level);

        OwnedGladiatorData starter = new OwnedGladiatorData(
            _nextRuntimeId++,
            displayName,
            level,
            exp,
            intelligence,
            upkeep,
            gladiatorClass,
            trait,
            personality,
            null,
            null
        );

        starter.FinalHealthVariancePercent = 0f;
        starter.FinalAttackVariancePercent = 0f;

        RefreshDerivedStats(starter, true);

        _ownedGladiators.Add(starter);

        if (verboseLog)
        {
            Debug.Log(
                $"[GladiatorManager] Starter gladiator granted. " +
                $"Name={starter.DisplayName}, Class={starter.GladiatorClass.className}, " +
                $"Trait={starter.Trait.traitName}, Personality={starter.Personality.personalityName}, " +
                $"Level={starter.Level}, Int={starter.Intelligence}",
                this
            );
        }
    }

    public void GrantVictoryXpToAllOwnedGladiators()
    {
        if (!_initialized)
        {
            Debug.LogError("[GladiatorManager] GrantVictoryXpToAllOwnedGladiators called before Initialize.", this);
            return;
        }

        if (_ownedGladiators.Count == 0)
        {
            if (verboseLog)
            {
                Debug.Log("[GladiatorManager] GrantVictoryXpToAllOwnedGladiators skipped because there are no owned gladiators.", this);
            }

            return;
        }

        int victoryXpAmount = _balance != null ? _balance.eodXpGainAmount : 500;
        int totalLevelUps = 0;

        for (int i = 0; i < _ownedGladiators.Count; i++)
        {
            OwnedGladiatorData gladiator = _ownedGladiators[i];
            if (gladiator == null)
            {
                continue;
            }

            gladiator.Exp += victoryXpAmount;

            int levelUpCount = ProcessLevelUps(gladiator);
            totalLevelUps += levelUpCount;

            if (verboseLog)
            {
                Debug.Log(
                    $"[GladiatorManager] Victory XP granted. " +
                    $"Name={gladiator.DisplayName}, AddedXp={victoryXpAmount}, Level={gladiator.Level}, Exp={gladiator.Exp}, LevelUps={levelUpCount}",
                    this
                );
            }
        }

        if (verboseLog)
        {
            Debug.Log(
                $"[GladiatorManager] Victory XP batch complete. OwnedCount={_ownedGladiators.Count}, TotalLevelUps={totalLevelUps}",
                this
            );
        }
    }

    private int ProcessLevelUps(OwnedGladiatorData gladiator)
    {
        if (gladiator == null)
        {
            return 0;
        }

        int levelUpCount = 0;

        while (true)
        {
            int requiredXp = GetRequiredXpForCurrentLevel(gladiator.Level);
            if (gladiator.Exp < requiredXp)
            {
                break;
            }

            gladiator.Exp -= requiredXp;
            gladiator.Level++;
            levelUpCount++;
        }

        if (levelUpCount > 0)
        {
            int upkeepPerLevel = _balance != null ? _balance.upkeepPerLevel : 10;
            gladiator.Upkeep = Mathf.Max(0, upkeepPerLevel * gladiator.Level);
            RefreshDerivedStats(gladiator, true);
        }

        return levelUpCount;
    }

    private int GetRequiredXpForCurrentLevel(int currentLevel)
    {
        int xpPerLevelMultiplier = _balance != null ? _balance.xpPerLevelMultiplier : 100;
        return Mathf.Max(1, currentLevel) * Mathf.Max(1, xpPerLevelMultiplier);
    }

    private void RefreshDerivedStats(OwnedGladiatorData gladiator, bool fullyHeal)
    {
        if (gladiator == null)
        {
            Debug.LogError("[GladiatorManager] RefreshDerivedStats received null gladiator.", this);
            return;
        }

        if (gladiator.GladiatorClass == null)
        {
            Debug.LogError("[GladiatorManager] RefreshDerivedStats failed because GladiatorClass is null.", this);
            return;
        }

        float oldCurrentHealth = gladiator.CurrentHealth;

        float baseHealth = Mathf.Max(0f, gladiator.GladiatorClass.baseHealth);
        float baseAttack = Mathf.Max(0f, gladiator.GladiatorClass.baseAttack);
        float baseAttackSpeed = Mathf.Max(0f, gladiator.GladiatorClass.attackSpeed);
        float baseMoveSpeed = Mathf.Max(0f, gladiator.GladiatorClass.moveSpeed);
        float baseAttackRange = Mathf.Max(0f, gladiator.GladiatorClass.attackRange);

        float levelScalePerLevel = _balance != null ? _balance.levelStatScalePerLevel : 0.01f;
        float perLevelMultiplier = 1f + levelScalePerLevel;
        if (perLevelMultiplier < 0f)
        {
            perLevelMultiplier = 0f;
        }

        float levelMultiplier = Mathf.Pow(perLevelMultiplier, Mathf.Max(0, gladiator.Level - 1));

        float finalHealthMultiplier = 1f + gladiator.FinalHealthVariancePercent;
        float finalAttackMultiplier = 1f + gladiator.FinalAttackVariancePercent;

        if (finalHealthMultiplier < 0f)
        {
            finalHealthMultiplier = 0f;
        }

        if (finalAttackMultiplier < 0f)
        {
            finalAttackMultiplier = 0f;
        }

        gladiator.CachedMaxHealth = baseHealth * levelMultiplier * finalHealthMultiplier;
        gladiator.CachedAttack = baseAttack * levelMultiplier * finalAttackMultiplier;
        gladiator.CachedAttackSpeed = baseAttackSpeed;
        gladiator.CachedMoveSpeed = baseMoveSpeed;
        gladiator.CachedAttackRange = baseAttackRange;

        if (fullyHeal)
        {
            gladiator.CurrentHealth = gladiator.CachedMaxHealth;
        }
        else
        {
            gladiator.CurrentHealth = Mathf.Clamp(oldCurrentHealth, 0f, gladiator.CachedMaxHealth);
        }
    }

    private static T PickRandomNonNull<T>(IReadOnlyList<T> list) where T : class
    {
        if (list == null || list.Count == 0)
        {
            return null;
        }

        int validCount = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            return null;
        }

        int targetIndex = Random.Range(0, validCount);

        for (int i = 0; i < list.Count; i++)
        {
            T item = list[i];
            if (item == null)
            {
                continue;
            }

            if (targetIndex == 0)
            {
                return item;
            }

            targetIndex--;
        }

        return null;
    }
}