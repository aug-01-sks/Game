using Rpg.Contracts;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 生命值 View。保留原类名以维持场景序列化引用。
/// </summary>
public class HealthBar : MonoBehaviour, IHealthPresentation
{
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Canvas healthCanvas;
    [SerializeField] private bool lookAtCamera = true;
    [SerializeField] private bool hideWhenDead = true;

    private Camera mainCamera;

    private void Awake()
    {
        healthSlider ??= GetComponentInChildren<Slider>();
        healthCanvas ??= GetComponentInChildren<Canvas>();
    }

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (!lookAtCamera)
        {
            return;
        }

        mainCamera ??= Camera.main;
        if (mainCamera != null)
        {
            transform.rotation = Quaternion.LookRotation(mainCamera.transform.forward, Vector3.up);
        }
    }

    public void Render(int currentHealth, int maxHealth)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = Mathf.Max(1, maxHealth);
            healthSlider.value = Mathf.Clamp(currentHealth, 0, maxHealth);
        }

        bool shouldBeVisible = !hideWhenDead || currentHealth > 0;
        if (gameObject.activeSelf != shouldBeVisible)
        {
            gameObject.SetActive(shouldBeVisible);
        }
    }

    public void SetMaxHealth(int maxHealth)
    {
        Render(maxHealth, maxHealth);
    }

    public void SetHealth(int currentHealth)
    {
        int maxHealth = healthSlider != null ? Mathf.RoundToInt(healthSlider.maxValue) : 1;
        Render(currentHealth, maxHealth);
    }
}
