using UnityEngine;

[CreateAssetMenu(fileName = "newCenterAttack", menuName = "BossAttack/Laser Attack")]
public class LaserAttack : BossAttack
{
    [SerializeField] private GameObject laserSFX;
    
    public override void Attack(Transform centerTransform, Transform targetTransform)
    {
        center = centerTransform;
        Instantiate(
            laserSFX,
            centerTransform.position,
            Quaternion.identity
        );
        GameObject temp = Instantiate(bulletSpawner, targetTransform.position, center.rotation);

    }
}
