using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponHitBoxDamage : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 20;
    [SerializeField] private LayerMask enemyLayer;

    private HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private void OnTriggerEnter(Collider other)
    {
        bool isEnemyLayer = (enemyLayer.value & (1 << other.gameObject.layer)) != 0;

        if (!isEnemyLayer)
        {
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();

        if (enemy == null)
        {
            return;
        }

        if (hitEnemies.Contains(enemy))
        {
            return;
        }

        enemy.TakeDamage(damage);
        hitEnemies.Add(enemy);
    }

    public void ResetHit()
    {
        hitEnemies.Clear();
    }
}
