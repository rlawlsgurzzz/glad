using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class InventoryManager : MonoBehaviour
{
    [SerializeField] private bool verboseLog = true;

    private readonly List<OwnedWeaponData> _ownedWeapons = new List<OwnedWeaponData>();

    private bool _initialized;
    private int _nextRuntimeId = 1;

    public IReadOnlyList<OwnedWeaponData> OwnedWeapons => _ownedWeapons;

    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _ownedWeapons.Clear();
        _nextRuntimeId = 1;

        _initialized = true;

        if (verboseLog)
        {
            Debug.Log("[InventoryManager] Initialized. Owned weapon contract ready.", this);
        }
    }

    public int GetOwnedWeaponCount()
    {
        return _ownedWeapons.Count;
    }

    public bool AddPurchasedWeaponFromMarketPreview(OwnedWeaponData marketPreview)
    {
        if (!_initialized)
        {
            Debug.LogError("[InventoryManager] AddPurchasedWeaponFromMarketPreview called before Initialize.", this);
            return false;
        }

        if (marketPreview == null)
        {
            Debug.LogError("[InventoryManager] marketPreview is null.", this);
            return false;
        }

        if (marketPreview.Weapon == null)
        {
            Debug.LogError("[InventoryManager] marketPreview.Weapon is null.", this);
            return false;
        }

        OwnedWeaponData purchased = new OwnedWeaponData(
            _nextRuntimeId++,
            marketPreview.DisplayName,
            marketPreview.Level,
            marketPreview.Weapon
        );

        purchased.FinalAttackBonusVariancePercent = marketPreview.FinalAttackBonusVariancePercent;
        purchased.FinalHealthBonusVariancePercent = marketPreview.FinalHealthBonusVariancePercent;
        purchased.CachedAttackBonus = marketPreview.CachedAttackBonus;
        purchased.CachedHealthBonus = marketPreview.CachedHealthBonus;

        _ownedWeapons.Add(purchased);

        if (verboseLog)
        {
            Debug.Log(
                $"[InventoryManager] Purchased weapon added. " +
                $"Name={purchased.DisplayName}, Level={purchased.Level}, RuntimeId={purchased.RuntimeId}",
                this
            );
        }

        return true;
    }

    public bool RemoveOwnedWeapon(OwnedWeaponData weapon)
    {
        if (!_initialized)
        {
            Debug.LogError("[InventoryManager] RemoveOwnedWeapon called before Initialize.", this);
            return false;
        }

        if (weapon == null)
        {
            Debug.LogError("[InventoryManager] weapon is null.", this);
            return false;
        }

        bool removed = _ownedWeapons.Remove(weapon);
        if (!removed)
        {
            Debug.LogWarning($"[InventoryManager] RemoveOwnedWeapon failed. Name={weapon.DisplayName}", this);
            return false;
        }

        if (verboseLog)
        {
            Debug.Log(
                $"[InventoryManager] Weapon removed. Name={weapon.DisplayName}, RuntimeId={weapon.RuntimeId}",
                this
            );
        }

        return true;
    }

    public void GrantRandomStarterWeapons(ContentDatabaseProvider contentDatabaseProvider)
    {
        if (!_initialized)
        {
            Debug.LogError("[InventoryManager] GrantRandomStarterWeapons called before Initialize.", this);
            return;
        }

        if (contentDatabaseProvider == null)
        {
            Debug.LogError("[InventoryManager] contentDatabaseProvider is null.", this);
            return;
        }

        if (_ownedWeapons.Count > 0)
        {
            if (verboseLog)
            {
                Debug.Log("[InventoryManager] Starter weapon grant skipped because owned weapon list is already populated.", this);
            }

            return;
        }

        IReadOnlyList<WeaponSO> sourceWeapons = contentDatabaseProvider.Weapons;
        if (sourceWeapons == null || sourceWeapons.Count == 0)
        {
            Debug.LogError("[InventoryManager] No weapons found in ContentDatabaseProvider.", this);
            return;
        }

        List<WeaponSO> validWeapons = new List<WeaponSO>(sourceWeapons.Count);
        for (int i = 0; i < sourceWeapons.Count; i++)
        {
            WeaponSO weapon = sourceWeapons[i];
            if (weapon != null)
            {
                validWeapons.Add(weapon);
            }
        }

        if (validWeapons.Count < 2)
        {
            Debug.LogError("[InventoryManager] At least 2 valid weapons are required for starter grant.", this);
            return;
        }

        int firstIndex = Random.Range(0, validWeapons.Count);
        int secondIndex = Random.Range(0, validWeapons.Count - 1);
        if (secondIndex >= firstIndex)
        {
            secondIndex++;
        }

        OwnedWeaponData firstWeapon = CreateStarterWeapon(validWeapons[firstIndex]);
        OwnedWeaponData secondWeapon = CreateStarterWeapon(validWeapons[secondIndex]);

        if (firstWeapon == null || secondWeapon == null)
        {
            Debug.LogError("[InventoryManager] Failed to create starter weapons.", this);
            return;
        }

        _ownedWeapons.Add(firstWeapon);
        _ownedWeapons.Add(secondWeapon);

        if (verboseLog)
        {
            Debug.Log(
                $"[InventoryManager] Starter weapons granted. " +
                $"Count={_ownedWeapons.Count}, " +
                $"Weapon1={firstWeapon.DisplayName}, " +
                $"Weapon2={secondWeapon.DisplayName}",
                this
            );
        }
    }

    private OwnedWeaponData CreateStarterWeapon(WeaponSO weapon)
    {
        if (weapon == null)
        {
            return null;
        }

        OwnedWeaponData ownedWeapon = new OwnedWeaponData(
            _nextRuntimeId++,
            weapon.weaponName,
            1,
            weapon
        );

        ownedWeapon.FinalAttackBonusVariancePercent = 0f;
        ownedWeapon.FinalHealthBonusVariancePercent = 0f;

        RefreshDerivedStats(ownedWeapon);

        return ownedWeapon;
    }

    private static void RefreshDerivedStats(OwnedWeaponData ownedWeapon)
    {
        if (ownedWeapon == null || ownedWeapon.Weapon == null)
        {
            return;
        }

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

        ownedWeapon.CachedAttackBonus = Mathf.Max(0f, ownedWeapon.Weapon.baseAttackBonus) * finalAttackMultiplier;
        ownedWeapon.CachedHealthBonus = Mathf.Max(0f, ownedWeapon.Weapon.baseHealthBonus) * finalHealthMultiplier;
    }
}