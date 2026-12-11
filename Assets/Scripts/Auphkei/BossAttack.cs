using UnityEngine;

[CreateAssetMenu(fileName = "BossAttack", menuName = "Scriptable Objects/BossAttack")]
public abstract class BossAttack : ScriptableObject
{
    public GameObject bulletSpawner;
    public Transform center;
    public Transform target;

    public abstract void Attack(Transform centerTransform, Transform targetTransform);
}
