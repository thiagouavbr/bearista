using UnityEngine;

/// <summary>
/// Controls 2.5D top-down player movement and smooth rotation.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Mobile Controls (Optional)")]
    [SerializeField] private VirtualJoystick virtualJoystick;

    private CharacterController _controller;
    private float _verticalVelocity;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        Move();
    }

    private void Move()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        if (virtualJoystick != null && virtualJoystick.Direction.sqrMagnitude > 0.01f)
        {
            horizontal = virtualJoystick.Direction.x;
            vertical = virtualJoystick.Direction.y;
        }

        Vector3 direction = new Vector3(horizontal, 0f, vertical).normalized;

        if (direction.sqrMagnitude >= 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        else
        {
            _verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 finalMovement = direction * moveSpeed;
        finalMovement.y = _verticalVelocity;

        _controller.Move(finalMovement * Time.deltaTime);
    }
}
