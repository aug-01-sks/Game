using UnityEngine;

public class RunAnimationController : MonoBehaviour
{
    [SerializeField] private CharacterAnimationController animationController;
    [SerializeField] private float moveThreshold = 0.1f;

    private void Awake()
    {
        if (animationController == null)
        {
            animationController = GetComponent<CharacterAnimationController>();
        }

        if (animationController == null)
        {
            animationController = gameObject.AddComponent<CharacterAnimationController>();
        }
    }

    private void Update()
    {
        if (animationController == null)
            return;

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        bool isMoving = new Vector2(moveX, moveZ).magnitude > moveThreshold;
        animationController.SetLocomotion(isMoving);
    }
}
