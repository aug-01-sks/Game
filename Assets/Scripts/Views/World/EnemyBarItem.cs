using UnityEngine;

/// <summary>Presentation-only world-space anchor for the Enemy health bar.</summary>
public class EnemyBarItem : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform enemy;

    [Header("Offset")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, 0f);

    private void Start()
    {
        enemy ??= transform.root;
    }

    private void LateUpdate()
    {
        if (enemy != null)
        {
            transform.position = enemy.position + offset;
        }
    }

    public void SetEnemy(Transform target)
    {
        enemy = target;
    }
}
