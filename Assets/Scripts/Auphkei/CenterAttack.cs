using UnityEngine;

[CreateAssetMenu(fileName = "newCenterAttack", menuName = "BossAttack/Center Attack")]
public class CenterAttack : BossAttack
{
    
    public override void Attack(Transform centerTransform, Transform targetTransform)
    {
        center = centerTransform;
        GameObject temp = Instantiate(bulletSpawner, center.position, center.rotation, center);
        temp.GetComponent<CircleBulletSpawner>().Initialize(targetTransform);

    }
}
