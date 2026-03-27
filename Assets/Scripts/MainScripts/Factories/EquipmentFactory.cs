using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EquipmentFactory : MonoBehaviour
{
    [SerializeField] private bool verboseLog = true;

    private ContentDatabaseProvider _contentDatabaseProvider;
    private RandomManager _randomManager;
    private BalanceSO _balance;
    private bool _initialized;

    public BalanceSO Balance => _balance;

    public void Initialize(ContentDatabaseProvider contentDatabaseProvider, RandomManager randomManager)
    {
        if (_initialized)
        {
            return;
        }

        _contentDatabaseProvider = contentDatabaseProvider;
        _randomManager = randomManager;
        _balance = _contentDatabaseProvider != null ? _contentDatabaseProvider.Balance : null;

        if (_contentDatabaseProvider == null)
        {
            Debug.LogError("[EquipmentFactory] contentDatabaseProvider is null.", this);
            return;
        }

        if (_randomManager == null)
        {
            Debug.LogError("[EquipmentFactory] randomManager is null.", this);
            return;
        }

        if (_balance == null)
        {
            Debug.LogError("[EquipmentFactory] BalanceSO is null.", this);
            return;
        }

        _initialized = true;

        if (verboseLog)
        {
            Debug.Log(
                $"[EquipmentFactory] Initialized. WeaponCount={_contentDatabaseProvider.Weapons.Count}",
                this
            );
        }
    }

    public MarketWeaponOffer CreateMarketWeaponOffer(int currentDay, int slotIndex)
    {
        if (!_initialized)
        {
            Debug.LogError("[EquipmentFactory] CreateMarketWeaponOffer called before Initialize.", this);
            return null;
        }

        WeaponSO weapon = PickRandomNonNull(_contentDatabaseProvider.Weapons);
        if (weapon == null)
        {
            Debug.LogError("[EquipmentFactory] Failed to create offer because WeaponSO is null.", this);
            return null;
        }

        int level = CalculateMarketLevel(currentDay);

        OwnedWeaponData preview = new OwnedWeaponData(
            0,
            weapon.weaponName,
            level,
            weapon
        );

        preview.FinalAttackBonusVariancePercent = _randomManager.NextFloatRange(
            RandomStreamType.Equipment,
            _balance.weaponFinalStatVarianceMinPercent,
            _balance.weaponFinalStatVarianceMaxPercent
        );

        preview.FinalHealthBonusVariancePercent = _randomManager.NextFloatRange(
            RandomStreamType.Equipment,
            _balance.weaponFinalStatVarianceMinPercent,
            _balance.weaponFinalStatVarianceMaxPercent
        );

        RefreshDerivedStats(preview);

        int price = Mathf.Max(0, level * _balance.weaponBuyPricePerLevel);
        MarketWeaponOffer offer = new MarketWeaponOffer(slotIndex, preview, price);

        if (verboseLog)
        {
            Debug.Log(
                $"[EquipmentFactory] Market weapon created. " +
                $"Slot={slotIndex}, Name={preview.DisplayName}, Level={preview.Level}, Price={price}",
                this
            );
        }

        return offer;
    }

    private int CalculateMarketLevel(int currentDay)
    {
        int safeDay = Mathf.Max(1, currentDay);

        float levelVariance = _randomManager.NextFloatRange(
            RandomStreamType.Equipment,
            _balance.weaponLevelVarianceMinPercent,
            _balance.weaponLevelVarianceMaxPercent
        );

        int level = Mathf.FloorToInt(safeDay * (1f + levelVariance));
        return Mathf.Max(1, level);
    }

    private void RefreshDerivedStats(OwnedWeaponData ownedWeapon)
    {
        if (ownedWeapon == null || ownedWeapon.Weapon == null)
        {
            Debug.LogError("[EquipmentFactory] RefreshDerivedStats failed because weapon data is invalid.", this);
            return;
        }

        float baseAttackBonus = Mathf.Max(0f, ownedWeapon.Weapon.baseAttackBonus);
        float baseHealthBonus = Mathf.Max(0f, ownedWeapon.Weapon.baseHealthBonus);

        float perLevelMultiplier = 1f + _balance.levelStatScalePerLevel;
        if (perLevelMultiplier < 0f)
        {
            perLevelMultiplier = 0f;
        }

        float levelMultiplier = Mathf.Pow(perLevelMultiplier, Mathf.Max(0, ownedWeapon.Level - 1));

        float finalAttackMultiplier = 1f + ownedWeapon.FinalAttackBonusVariancePercent;
        float finalHealthMultiplier = 1f + ownedWeapon.FinalHealthBonusVariancePercent;

        if (finalAttackMultiplier < 0f)
        {
            finalAttackMultiplier = 0f;
        }

        if (finalHealthMultiplier < 0f)
        {
            finalHealthMultiplier = 0f;
        }

        ownedWeapon.CachedAttackBonus = baseAttackBonus * levelMultiplier * finalAttackMultiplier;
        ownedWeapon.CachedHealthBonus = baseHealthBonus * levelMultiplier * finalHealthMultiplier;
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

        int targetIndex = _randomManager.NextInt(RandomStreamType.Equipment, 0, validCount);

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