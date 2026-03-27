using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RecruitFactory : MonoBehaviour
{
    [SerializeField] private bool verboseLog = true;

    private ContentDatabaseProvider _contentDatabaseProvider;
    private SessionManager _sessionManager;
    private RandomManager _randomManager;
    private BalanceSO _balance;
    private bool _initialized;

    public BalanceSO Balance => _balance;

    public void Initialize(
        ContentDatabaseProvider contentDatabaseProvider,
        SessionManager sessionManager,
        RandomManager randomManager)
    {
        if (_initialized)
        {
            return;
        }

        _contentDatabaseProvider = contentDatabaseProvider;
        _sessionManager = sessionManager;
        _randomManager = randomManager;
        _balance = _contentDatabaseProvider != null ? _contentDatabaseProvider.Balance : null;

        if (_contentDatabaseProvider == null)
        {
            Debug.LogError("[RecruitFactory] contentDatabaseProvider is null.", this);
            return;
        }

        if (_sessionManager == null)
        {
            Debug.LogError("[RecruitFactory] sessionManager is null.", this);
            return;
        }

        if (_randomManager == null)
        {
            Debug.LogError("[RecruitFactory] randomManager is null.", this);
            return;
        }

        if (_balance == null)
        {
            Debug.LogError("[RecruitFactory] BalanceSO is null.", this);
            return;
        }

        _initialized = true;

        if (verboseLog)
        {
            Debug.Log(
                $"[RecruitFactory] Initialized. " +
                $"GladiatorClassCount={_contentDatabaseProvider.GladiatorClasses.Count}, " +
                $"TraitCount={_contentDatabaseProvider.Traits.Count}, " +
                $"PersonalityCount={_contentDatabaseProvider.Personalities.Count}",
                this
            );
        }
    }

    public MarketGladiatorOffer CreateMarketGladiatorOffer(int currentDay, int slotIndex)
    {
        if (!_initialized)
        {
            Debug.LogError("[RecruitFactory] CreateMarketGladiatorOffer called before Initialize.", this);
            return null;
        }

        GladiatorClassSO gladiatorClass = PickRandomNonNull(_contentDatabaseProvider.GladiatorClasses);
        TraitSO trait = PickRandomNonNull(_contentDatabaseProvider.Traits);
        PersonalitySO personality = PickRandomNonNull(_contentDatabaseProvider.Personalities);

        if (gladiatorClass == null)
        {
            Debug.LogError("[RecruitFactory] Failed to create offer because GladiatorClassSO is null.", this);
            return null;
        }

        if (trait == null)
        {
            Debug.LogError("[RecruitFactory] Failed to create offer because TraitSO is null.", this);
            return null;
        }

        if (personality == null)
        {
            Debug.LogError("[RecruitFactory] Failed to create offer because PersonalitySO is null.", this);
            return null;
        }

        int level = CalculateMarketLevel(currentDay);
        int intelligence = NextIntInclusive(_balance.intelligenceMin, _balance.intelligenceMax);
        int upkeep = Mathf.Max(0, _balance.upkeepPerLevel * level);
        string displayName = _sessionManager.ConsumeNextClassName(gladiatorClass.className);

        OwnedGladiatorData preview = new OwnedGladiatorData(
            0,
            displayName,
            level,
            0,
            intelligence,
            upkeep,
            gladiatorClass,
            trait,
            personality,
            null,
            null
        );

        preview.FinalHealthVariancePercent = _randomManager.NextFloatRange(
            RandomStreamType.Recruit,
            _balance.gladiatorFinalStatVarianceMinPercent,
            _balance.gladiatorFinalStatVarianceMaxPercent
        );

        preview.FinalAttackVariancePercent = _randomManager.NextFloatRange(
            RandomStreamType.Recruit,
            _balance.gladiatorFinalStatVarianceMinPercent,
            _balance.gladiatorFinalStatVarianceMaxPercent
        );

        RefreshDerivedStats(preview, true);

        int price = Mathf.Max(0, level * _balance.gladiatorBuyPricePerLevel);
        MarketGladiatorOffer offer = new MarketGladiatorOffer(slotIndex, preview, price);

        if (verboseLog)
        {
            Debug.Log(
                $"[RecruitFactory] Market gladiator created. " +
                $"Slot={slotIndex}, Name={preview.DisplayName}, Class={preview.GladiatorClass.className}, " +
                $"Level={preview.Level}, Int={preview.Intelligence}, Price={price}",
                this
            );
        }

        return offer;
    }

    private int CalculateMarketLevel(int currentDay)
    {
        int safeDay = Mathf.Max(1, currentDay);

        float levelVariance = _randomManager.NextFloatRange(
            RandomStreamType.Recruit,
            _balance.gladiatorLevelVarianceMinPercent,
            _balance.gladiatorLevelVarianceMaxPercent
        );

        int level = Mathf.FloorToInt(safeDay * (1f + levelVariance));
        return Mathf.Max(1, level);
    }

    private int NextIntInclusive(int minInclusive, int maxInclusive)
    {
        if (maxInclusive < minInclusive)
        {
            (minInclusive, maxInclusive) = (maxInclusive, minInclusive);
        }

        return _randomManager.NextInt(
            RandomStreamType.Recruit,
            minInclusive,
            maxInclusive + 1
        );
    }

    private void RefreshDerivedStats(OwnedGladiatorData gladiator, bool fullyHeal)
    {
        if (gladiator == null)
        {
            Debug.LogError("[RecruitFactory] RefreshDerivedStats received null gladiator.", this);
            return;
        }

        if (gladiator.GladiatorClass == null)
        {
            Debug.LogError("[RecruitFactory] RefreshDerivedStats failed because GladiatorClass is null.", this);
            return;
        }

        float oldCurrentHealth = gladiator.CurrentHealth;

        float baseHealth = Mathf.Max(0f, gladiator.GladiatorClass.baseHealth);
        float baseAttack = Mathf.Max(0f, gladiator.GladiatorClass.baseAttack);
        float baseAttackSpeed = Mathf.Max(0f, gladiator.GladiatorClass.attackSpeed);
        float baseMoveSpeed = Mathf.Max(0f, gladiator.GladiatorClass.moveSpeed);
        float baseAttackRange = Mathf.Max(0f, gladiator.GladiatorClass.attackRange);

        float perLevelMultiplier = 1f + _balance.levelStatScalePerLevel;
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

    private T PickRandomNonNull<T>(IReadOnlyList<T> list) where T : class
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

        int targetIndex = _randomManager.NextInt(RandomStreamType.Recruit, 0, validCount);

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