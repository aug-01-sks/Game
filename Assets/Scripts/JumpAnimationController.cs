using UnityEngine;

public class JumpAnimationController : MonoBehaviour
{
    [SerializeField] private CharacterAnimationController animationController;

    [Header("Ground Check")]
    [SerializeField] private string groundTag = "Ground";

    private bool isGrounded;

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
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            isGrounded = false;
            animationController.TryPlayJump();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(groundTag))
        {
            SetGrounded();
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag(groundTag))
        {
            SetGrounded();
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag(groundTag))
        {
            isGrounded = false;
        }
    }

    private void SetGrounded()
    {
        isGrounded = true;
    }
}
