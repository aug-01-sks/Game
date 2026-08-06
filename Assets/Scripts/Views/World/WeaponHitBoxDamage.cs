using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 武器碰撞 View：只报告本次攻击碰到了哪个敌人。
/// </summary>
public class WeaponHitBoxDamage : MonoBehaviour
{
    public event Action<Enemy> EnemyEntered;

    [SerializeField] private LayerMask enemyLayer;

    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private void OnTriggerEnter(Collider other)
    {
        bool isEnemyLayer = (enemyLayer.value & (1 << other.gameObject.layer)) != 0;
        if (!isEnemyLayer)
        {
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy == null || !hitEnemies.Add(enemy))
        {
            return;
        }

        EnemyEntered?.Invoke(enemy);
    }

    public void ResetHit()
    {
        hitEnemies.Clear();
    }
}
