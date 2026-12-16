using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _speed = 5f;
    [SerializeField] private Rigidbody2D _rb;

    private InputSystem_Actions _actions;
    private Vector2 _moveInput;

    private void Awake()
    {
        _actions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        _actions.Player.Enable();
    }

    private void OnDisable()
    {
        _actions.Player.Disable();
    }

    private void OnDestroy()
    {
        _actions.Dispose();
    }

    private void Update()
    {
        _moveInput = _actions.Player.Move.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        Move(_moveInput);
    }

    private void Move(Vector2 direction)
    {
        _rb.linearVelocityX = direction.x * _speed;
    }
}