using System;
using System.Collections.Generic;
using UnityEngine;

public class EmployeeMovement : MonoBehaviour
{
    [Header( "손님과 공유하는 A* 길찾기" )]
    [SerializeField]
    private PathFinding pathFinding;

    [Header( "이동 설정" )]
    [SerializeField]
    private float moveSpeed = 2f;

    [Header( "외형 - 좌우 반전 대상" )]
    [SerializeField]
    private Transform transVisual;
    [SerializeField]
    private Animator anim;

    private static readonly int HashIsMove = Animator.StringToHash( "isMove" );
    private List<Node> currentPath;
    private int pathIndex;
    private Vector3 targetPosition;
    private bool animationNeedsSync;

    public event Action OnArrived;
    public event Action OnMoveFailed;

    public bool IsMoving { get; private set; }
    public Vector3 TargetPosition => targetPosition;

    public void InitData( PathFinding pathFind )
    {
        ResetMovement();
        pathFinding = pathFind;
    }

    public bool SetMoveSpeed( float speed )
    {
        if( float.IsNaN( speed ) || float.IsInfinity( speed ) || speed <= 0f )
            return false;

        moveSpeed = speed;
        return true;
    }

    public bool MoveTo( Vector3 destination )
    {
        StopMove();

        if( isActiveAndEnabled == false || moveSpeed <= 0f || float.IsNaN( moveSpeed ) || float.IsInfinity( moveSpeed ) )
            return FailMove();

        if( pathFinding == null || pathFinding.gridManager == null )
        {
            Debug.LogError( "직원 PathFinding 또는 GridManager가 연결되지 않았습니다.", this );
            return FailMove();
        }

        if( float.IsNaN( destination.x ) || float.IsInfinity( destination.x ) || float.IsNaN( destination.y ) || float.IsInfinity( destination.y ) )
            return FailMove();

        targetPosition = destination;
        targetPosition.z = transform.position.z;
        currentPath = pathFinding.FindPath( transform.position, targetPosition );

        if( currentPath == null )
            return FailMove();

        pathIndex = 0;
        IsMoving = true;
        animationNeedsSync = true;
        return true;
    }

    public void StopMove()
    {
        ResetMovement();
    }

    private void ResetMovement()
    {
        IsMoving = false;
        currentPath = null;
        pathIndex = 0;
        animationNeedsSync = true;
    }

    private void Update()
    {
        if( IsMoving == false )
            return;

        if( pathFinding == null || pathFinding.gridManager == null )
        {
            FailMove();
            return;
        }

        // 노드 중심을 모두 지난 뒤 실제 작업 위치까지 이동한다.
        Vector3 waypoint = pathIndex < currentPath.Count ? currentPath[ pathIndex ].worldPos : targetPosition;
        waypoint.z = transform.position.z;

        var node = pathFinding.gridManager.GetNodeFromWorldPos( waypoint );
        if( node == null || node.walkable == false )
        {
            FailMove();
            return;
        }

        ReflashDirection( waypoint );
        transform.position = Vector3.MoveTowards( transform.position, waypoint, moveSpeed * Time.deltaTime );

        if( ( transform.position - waypoint ).sqrMagnitude > 0.000001f )
            return;

        transform.position = waypoint;

        if( pathIndex < currentPath.Count )
        {
            pathIndex++;
            return;
        }

        StopMove();
        OnArrived?.Invoke();
    }

    private bool FailMove()
    {
        StopMove();
        OnMoveFailed?.Invoke();
        return false;
    }

    private void OnEnable()
    {
        animationNeedsSync = true;
    }

    private void LateUpdate()
    {
        SyncAnimation();
    }

    private void SyncAnimation()
    {
        if( !animationNeedsSync || anim == null || !anim.isActiveAndEnabled ||
            !anim.isInitialized || anim.runtimeAnimatorController == null )
            return;

        anim.SetBool( HashIsMove, IsMoving );
        animationNeedsSync = false;
    }

    private void ReflashDirection( Vector3 waypoint )
    {
        if( transVisual == null )
            return;

        Vector3 scale = transVisual.localScale;

        if( waypoint.x > transform.position.x )
            scale.x = -Mathf.Abs( scale.x );
        else if( waypoint.x < transform.position.x )
            scale.x = Mathf.Abs( scale.x );

        transVisual.localScale = scale;
    }

    private void OnDisable()
    {
        StopMove();
        SyncAnimation();
    }
}
