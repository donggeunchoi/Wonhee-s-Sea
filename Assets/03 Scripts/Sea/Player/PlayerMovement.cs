using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _maxSpeed = 3f;

    private const float Acceleration = 10f;
    internal const float DeadZone = 0.15f;

    private PlayerRoot _owner;
    private Rigidbody2D _body;
    private PlayerMovementAnimation _animation;
    private bool _attackLocked;
    private bool _movementSuppressed;
    private DepthCalculator _depthCalculator;

    public void Init(PlayerRoot owner)
    {
        _owner = owner;
        _body = owner.Rb;
        _animation = GetComponent<PlayerMovementAnimation>();
        if (_body == null) return;

        _body.gravityScale = 0f;
        _body.drag = 3f;
        _body.angularDrag = 3f;
        _body.interpolation = RigidbodyInterpolation2D.Interpolate;
        _body.freezeRotation = true;
    }

    public void SetSurfaceBoundary(DepthCalculator depthCalculator)
    {
        _depthCalculator = depthCalculator;
    }

    public void SetMovementSuppressed(bool suppressed)
    {
        _movementSuppressed = suppressed;
    }

    public void SetAttackLocked(bool locked)
    {
        _attackLocked = locked;
        if (!locked) return;

        if (_body != null)
            _body.velocity = Vector2.zero;

        _animation?.SetMoving(false);
    }

    private void FixedUpdate()
    {
        if (_owner == null || _owner.Input == null || _body == null) return;

        if (_depthCalculator != null && _body.position.y > _depthCalculator.SurfaceY)
            _body.position = new Vector2(_body.position.x, _depthCalculator.SurfaceY);

        if (_attackLocked)
        {
            _body.velocity = Vector2.zero;
            _animation?.SetMoving(false);
            return;
        }

        Vector2 direction = _movementSuppressed ? Vector2.zero : _owner.Input.Move;
        if (direction.sqrMagnitude < DeadZone * DeadZone)
            direction = Vector2.zero;

        float speed = _maxSpeed + (_owner.Equipment?.BonusMoveSpeed ?? 0f);
        Vector2 velocity = Vector2.Lerp(
            _body.velocity, direction * speed, Acceleration * Time.fixedDeltaTime);

        if (_depthCalculator != null && velocity.y > 0f)
        {
            float distanceToSurface = Mathf.Max(0f, _depthCalculator.SurfaceY - _body.position.y);
            velocity.y = Mathf.Min(velocity.y, distanceToSurface / Time.fixedDeltaTime);
        }

        _body.velocity = velocity;

        _animation?.ApplyMovement(direction);
    }

    private void OnDisable()
    {
        _attackLocked = false;
        _movementSuppressed = false;

        if (_body != null)
            _body.velocity = Vector2.zero;

        _animation?.SetMoving(false);
    }
}
