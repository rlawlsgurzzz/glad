using UnityEngine;

[CreateAssetMenu(menuName = "Prototype/Content/Weapon")]
public sealed class WeaponSO : ScriptableObject
{
    public Sprite icon;
    public string weaponName = "Sword";
    public float baseAttackBonus = 5f;
    public float baseHealthBonus = 0f;
}