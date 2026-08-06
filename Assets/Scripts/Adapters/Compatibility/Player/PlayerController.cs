using UnityEngine;

/// <summary>
/// 玩家移动 Controller。统一读取移动和跳跃输入，并驱动动画 View。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private CharacterAnimationController animationController;
    [SerializeField] private float _moveSpeed = 10f;
    [SerializeField] private float _jumpSpeed = 10f;
    [SerializeField] private float _turnSpeed = 720f;
    [SerializeField] private float _acceleeration = 25f;
    [SerializeField] private float _deceleration = 30f;
    [SerializeField] private float moveAnimationThreshold = 0.1f;
    [SerializeField] private string groundTag = "Ground";

    private Vector3 _inputDirection;
    private Vector3 _currentVelocity;
    private bool _shouldJump;
    private bool _isGrounded;

    private void Awake()
    {
        _rigidbody ??= GetComponent<Rigidbody>();
        animationController ??= GetComponent<CharacterAnimationController>();
    }

    private void Update()
    {
        ReadMoveInput();
        QueueJump();

        bool moving = _inputDirection.sqrMagnitude > moveAnimationThreshold * moveAnimationThreshold;
        animationController?.SetLocomotion(moving);
    }

    private void FixedUpdate()
    {
        Move();
        RotateByMoveDirection();
        ApplyJump();
    }

    private void ReadMoveInput()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        _inputDirection = Vector3.ClampMagnitude(new Vector3(moveX, 0f, moveZ), 1f);
    }

    private void Move()
    {
        Vector3 targetVelocity = _inputDirection * _moveSpeed;
        float speedChange = _inputDirection.sqrMagnitude > 0.001f ? _acceleeration : _deceleration;
        _currentVelocity = Vector3.MoveTowards(
            _currentVelocity,
            targetVelocity,
            speedChange * Time.fixedDeltaTime);

        _rigidbody.MovePosition(_rigidbody.position + _currentVelocity * Time.fixedDeltaTime);
    }

    private void RotateByMoveDirection()
    {
        if (_inputDirection.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(_inputDirection, Vector3.up);
        Quaternion nextRotation = Quaternion.RotateTowards(
            _rigidbody.rotation,
            targetRotation,
            _turnSpeed * Time.fixedDeltaTime);
        _rigidbody.MoveRotation(nextRotation);
    }

    private void QueueJump()
    {
        if (!Input.GetKeyDown(KeyCode.Space) || !_isGrounded)
        {
            return;
        }

        _shouldJump = true;
        _isGrounded = false;
        animationController?.TryPlayJump();
    }

    private void ApplyJump()
    {
        if (!_shouldJump)
        {
            return;
        }

        _rigidbody.AddForce(Vector3.up * _jumpSpeed, ForceMode.Impulse);
        _shouldJump = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        SetGroundedFromCollision(collision, true);
    }

    private void OnCollisionStay(Collision collision)
    {
        SetGroundedFromCollision(collision, true);
    }

    private void OnCollisionExit(Collision collision)
    {
        SetGroundedFromCollision(collision, false);
    }

    private void SetGroundedFromCollision(Collision collision, bool grounded)
    {
        if (collision.gameObject.CompareTag(groundTag))
        {
            _isGrounded = grounded;
        }
    }
}
