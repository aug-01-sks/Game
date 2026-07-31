using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private float _moveSpeed = 10f;
    [SerializeField] private float _jumpSpeed = 10f;
    [SerializeField] private float _turnSpeed = 720f;
    [SerializeField] private float _acceleeration = 25f;
    [SerializeField] private float _deceleration = 30f;

    private Vector3 _inputDirection;
    private Vector3 _currentVelocity;
    private bool _shouldJump;
    private bool _isGrounded;

    //private void Start()
    //{
    //    Cursor.lockState = CursorLockMode.Locked;
    //}
    private void Update()
    {
        ReadMoveInput();
        Jump();
        //RotateByMoveDirection();
    }
    private void ReadMoveInput()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        //Vector3 direction = new Vector3(moveX, 0, moveZ);
        //_moveDirection = Vector3.ClampMagnitude(direction, 1f);
        _inputDirection = new Vector3(moveX, 0f, moveZ);
        _inputDirection = Vector3.ClampMagnitude(_inputDirection, 1f);
    }

    private void FixedUpdate()
    {
        Move();
        RotateByMoveDirection();
        ApplyJump();
    }

    private void Move()
    {
        Vector3 targetVelocity = _inputDirection * _moveSpeed;
        float speedChange = _inputDirection.sqrMagnitude > 0.001f ? _acceleeration : _deceleration;
        _currentVelocity = Vector3.MoveTowards(_currentVelocity, targetVelocity, speedChange * Time.fixedDeltaTime);
        _rigidbody.MovePosition(_rigidbody.position + _currentVelocity * Time.fixedDeltaTime);
    }

    private void RotateByMoveDirection()
    {
        if (_inputDirection.sqrMagnitude < 0.001f) return;
        Quaternion targetRotation = Quaternion.LookRotation(_inputDirection, Vector3.up);
        Quaternion nextRotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _turnSpeed * Time.deltaTime);
        _rigidbody.MoveRotation(nextRotation);
    }
    private void Jump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && _isGrounded)
        {
            _shouldJump = true;
        }
    }
    private void ApplyJump()
    {
        //Vector3 nextPosition = transform.position + _moveDirection * _moveSpeed * Time.fixedDeltaTime;
        //_rigidbody.MovePosition(nextPosition);
        if (!_shouldJump) return;
        
        _rigidbody.AddForce(Vector3.up * _jumpSpeed, ForceMode.Impulse);
        _shouldJump = false;
        _isGrounded = false;
        
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            _isGrounded = true;
        }
    }
}
