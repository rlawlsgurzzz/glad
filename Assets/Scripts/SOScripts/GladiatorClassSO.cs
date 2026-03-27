using UnityEngine;

[CreateAssetMenu(menuName = "Prototype/Content/Gladiator Class")]
public sealed class GladiatorClassSO : ScriptableObject
{
    public Sprite icon;
    public string className = "Warrior";
    public float baseHealth = 100f;
    public float baseAttack = 10f;
    public float attackSpeed = 1f;
    public float moveSpeed = 3f;
    public float attackRange = 30f;

}