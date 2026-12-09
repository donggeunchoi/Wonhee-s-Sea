using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishController : MonoBehaviour
{

    [SerializeField] private float _moveRangeX = 5f;
    [SerializeField] private Transform _visual;
    [SerializeField] private float _fleeDuration = 2f;
    [SerializeField] private float _fleeSpeedMultiplier = 1.5f;

    private const float ObstacleRadius = 0.2f;
    private const float ObstacleLookAhead = 0.12f;
    private const float SeparationRadius = 1.1f;

    private FishState _state = FishState.Patrol;
    private readonly Collider2D[] _nearbyFish = new Collider2D[ 12 ];
    private ContactFilter2D _fishFilter;

    private Vector3 _startPosition;
    private int _direction = 1;
    private float _cooldownTimer = 0f;
    private float _fleeTimer = 0f;

    private FishRoot _owner;
    private Transform _targetTr;
    private IDamageable _targetDamageable;

    private Vector3 _fleeDirection;
    private DepthCalculator _depthCalculator;
    private LayerMask _obstacleLayers;

    public void SetSurfaceBoundary(DepthCalculator depthCalculator)
    {
        _depthCalculator = depthCalculator;
    }

    public void SetObstacleLayers( LayerMask obstacleLayers )
    {
        _obstacleLayers = obstacleLayers;
    }

    public void Init(FishRoot owner)
    {
        _owner = owner;

        if (_owner == null || _owner.Data == null)
        {
            Debug.LogError("FishController Init 실패: owner 또는 data가 null", this);
            enabled = false;
            return;
        }

        _fishFilter.SetLayerMask( LayerMask.GetMask( "Fish" ) );
        _fishFilter.useTriggers = true;
        ResetForSpawn();

        if (_owner.Sensor != null)
        {
            _owner.Sensor.OnTargetEnter += HandleTargetEnter;
            _owner.Sensor.OnTargetExit += HandleTargetExit;
        }

        if (_owner.Stats != null)
        {
            _owner.Stats.OnHit += HandleHit;
        }
    }

    public void ResetForSpawn()
    {
        _state = FishState.Patrol;
        _targetTr = null;
        _targetDamageable = null;
        _cooldownTimer = 0f;
        _fleeTimer = 0f;
        _direction = Random.Range(0, 2) == 0 ? 1 : -1;
        _startPosition = transform.position;
        UpdateFacing(Vector3.right * _direction);
    }

    private void OnDisable()
    {
        HandleTargetExit();
    }

    private void OnDestroy()
    {
        if (_owner == null) return;

        if (_owner.Sensor != null)
        {
            _owner.Sensor.OnTargetEnter -= HandleTargetEnter;
            _owner.Sensor.OnTargetExit -= HandleTargetExit;
        }

        if (_owner.Stats != null)
        {
            _owner.Stats.OnHit -= HandleHit;
        }
    }

    private void HandleTargetEnter(Transform targetTr)
    {
        _targetTr = targetTr;
        _targetDamageable = targetTr != null ? targetTr.GetComponentInParent<IDamageable>() : null;
    }

    private void HandleTargetExit()
    {
        _targetTr = null;
        _targetDamageable = null;

        if (_state == FishState.Chase)
            _state = FishState.Patrol;
    }

    private void HandleHit(DamageInfo info)
    {
        if (info.Attacker == null) return;

        Transform attackerTr = info.Attacker.transform;

        if (_owner.Data.isAttack)
        {
            _targetTr = attackerTr;
            _targetDamageable = attackerTr.GetComponentInParent<IDamageable>();
            _state = FishState.Chase;
            return;
        }

        StartFlee(attackerTr);
    }

    private void StartFlee(Transform threat)
    {
        _fleeDirection = (transform.position - threat.position).normalized;

        if (_fleeDirection.sqrMagnitude <= 0.001f)
            _fleeDirection = Vector3.right * _direction;

        _fleeTimer = _fleeDuration;
        _state = FishState.Flee;
    }

    private void Update()
    {
        if (_owner == null || _owner.Data == null)
            return;

        if (_cooldownTimer > 0f)
            _cooldownTimer -= Time.deltaTime;

        switch (_state)
        {
            case FishState.Flee:
                UpdateFlee();
                return;

            case FishState.AttackDelay:
                UpdateAttackDelay();
                return;
        }

        if (!_owner.Data.isAttack)
        {
            if (_targetTr != null)
            {
                StartFlee(_targetTr);
                UpdateFlee();
            }
            else
            {
                Patrol();
            }

            return;
        }

        if (_targetTr == null)
        {
            Patrol();
            return;
        }

        float distance = Vector2.Distance(transform.position, _targetTr.position);

        if (_cooldownTimer > 0f)
        {
            _state = FishState.AttackDelay;
            UpdateFacing((_targetTr.position - transform.position).normalized);
            return;
        }

        if( distance <= _owner.Data.attackRange && !IsBlocked( _targetTr.position - transform.position ) )
        {
            Attack();
            return;
        }

        if (distance <= _owner.Data.detectionRange * 5f)
        {
            _state = FishState.Chase;
            Chase();
        }
        else
        {
            _targetTr = null;
            _targetDamageable = null;
            _state = FishState.Patrol;
            Patrol();
        }
    }

    private void UpdateAttackDelay()
    {
        if (_targetTr == null)
        {
            _state = FishState.Patrol;
            return;
        }

        UpdateFacing((_targetTr.position - transform.position).normalized);

        if (_cooldownTimer <= 0f)
        {
            _state = FishState.Chase;
        }
    }

    private void UpdateFlee()
    {
        _fleeTimer -= Time.deltaTime;

        Vector3 direction = _fleeDirection;
        if (_depthCalculator != null && transform.position.y >= _depthCalculator.SurfaceY && direction.y > 0f)
            direction = Vector3.right * (Mathf.Approximately(direction.x, 0f) ? _direction : Mathf.Sign(direction.x));

        float distance = _owner.Data.moveSpeed * _fleeSpeedMultiplier / 3f * Time.deltaTime;
        if( !TrySwim( direction * distance, ObstacleLookAhead ) )
        {
            Vector3 vertical = direction.y < 0f ? Vector3.down : Vector3.up;
            if( !TrySwimAround( direction, vertical, distance ) )
                TrySwimAround( direction, -vertical, distance );
        }

        if (_fleeTimer <= 0f)
        {
            _startPosition = transform.position;
            if (!Mathf.Approximately(_fleeDirection.x, 0f))
                _direction = _fleeDirection.x > 0f ? 1 : -1;

            _state = FishState.Patrol;
        }
    }

    private void Patrol()
    {
        _state = FishState.Patrol;
        Vector3 position = transform.position;
        if( Mathf.Abs( position.x - _startPosition.x ) > _moveRangeX )
            _startPosition = position;

        float distance = _owner.Data.moveSpeed / 3f * Time.deltaTime;
        if( distance <= 0f )
            return;

        float endX = _startPosition.x + _direction * _moveRangeX;
        float displacement = Mathf.MoveTowards( position.x, endX, distance ) - position.x;
        if( TrySwim( Vector3.right * displacement, ObstacleLookAhead ) )
            return;

        _direction *= -1;
        UpdateFacing( Vector3.right * _direction );
    }

    private void Chase()
    {
        if (_targetTr == null)
        {
            Patrol();
            return;
        }

        Vector3 dir = (_targetTr.position - transform.position).normalized;
        TrySwim( dir * ( _owner.Data.moveSpeed * 1.5f / 5f ) * Time.deltaTime );
    }

    private bool TrySwimAround( Vector3 direction, Vector3 vertical, float distance )
    {
        if( vertical.y > 0f && _depthCalculator != null && transform.position.y >= _depthCalculator.SurfaceY )
            return false;

        return TrySwim( ( direction + vertical ).normalized * distance, ObstacleLookAhead ) ||
            TrySwim( vertical * distance, ObstacleLookAhead );
    }

    private bool TrySwim( Vector3 displacement, float lookAhead = 0f )
    {
        if( displacement.sqrMagnitude <= Mathf.Epsilon )
            return false;

        float separation = GetVerticalSeparation();
        if( !Mathf.Approximately( separation, 0f ) )
        {
            Vector3 offset = Vector3.up * ( separation * displacement.magnitude );
            if( TryMove( displacement + offset, lookAhead ) )
                return true;
        }

        return TryMove( displacement, lookAhead );
    }

    private bool TryMove( Vector3 displacement, float lookAhead )
    {
        if( _depthCalculator != null )
            displacement.y = Mathf.Min( displacement.y, _depthCalculator.SurfaceY - transform.position.y );

        if( displacement.sqrMagnitude <= Mathf.Epsilon ||
            IsBlocked( displacement + displacement.normalized * lookAhead ) )
            return false;

        transform.position += displacement;
        UpdateFacing( displacement );
        return true;
    }

    private float GetVerticalSeparation()
    {
        Rigidbody2D body = _owner.Rb;
        if( body == null || _fishFilter.layerMask.value == 0 )
            return 0f;

        Vector2 position = transform.position;
        float closestDistance = SeparationRadius;
        float separation = 0f;
        int count = Physics2D.OverlapCircle( position, SeparationRadius, _fishFilter, _nearbyFish );
        for( int i = 0; i < count; i++ )
        {
            Rigidbody2D other = _nearbyFish[ i ].attachedRigidbody;
            if( other == null || other == body )
                continue;

            Vector2 difference = position - (Vector2)other.transform.position;
            float distance = difference.magnitude;
            if( distance >= closestDistance )
                continue;

            closestDistance = distance;
            float side = Mathf.Abs( difference.y ) > 0.04f
                ? Mathf.Sign( difference.y )
                : ( body.GetInstanceID() < other.GetInstanceID() ? -1f : 1f );
            separation = side * ( 1f - distance / SeparationRadius );
        }

        return separation;
    }

    private bool IsBlocked( Vector2 displacement )
    {
        float distance = displacement.magnitude;
        return _obstacleLayers.value != 0 && distance > Mathf.Epsilon &&
            Physics2D.CircleCast( transform.position, ObstacleRadius, displacement / distance, distance, _obstacleLayers.value ).collider != null;
    }

    private void Attack()
    {
        if (_targetTr == null) return;

        if (_owner.Data.attackSpeed <= 0f)
            return;

        _cooldownTimer = 10f / _owner.Data.attackSpeed; // 데이터 값이 너무 높아서 추후 수정
        _state = FishState.AttackDelay;

        if (_targetDamageable == null || _targetDamageable.IsDead)
            return;

        Vector2 dir = (_targetTr.position - transform.position).normalized;

        _targetDamageable.TakeDamage(
            new DamageInfo(gameObject, _owner.Data.attackDamage, _targetTr.position, dir)
        );
    }

    private void UpdateFacing(Vector3 moveDir)
    {
        if (_visual == null) return;

        Vector3 scale = _visual.localScale;
        float absX = Mathf.Abs(scale.x);

        if (moveDir.x > 0f)
            scale.x = -absX;
        else if (moveDir.x < 0f)
            scale.x = absX;

        _visual.localScale = scale;
    }
}
