using System;
using System.Collections.Generic;
using UnityEngine;

public class Employee : MonoBehaviour
{
    [Header( "직원 정보 - InitData로 초기화" )]
    [SerializeField]
    private int employeeId;
    [SerializeField]
    private EmployeeType employeeType;

    [Header( "직원 움직임" )]
    [SerializeField]
    private EmployeeMovement movement;

    [Header( "직원 인벤토리" )]
    [SerializeField]
    private Inventory inventory;

    [Header( "업무 탐색 간격" )]
    [SerializeField]
    private float searchInterval = 1f;

    [Header( "현재 업무 상태" )]
    [SerializeField]
    private EWorkState workState;

    private const float WORK_TIME = 0.5f;
    private bool isWorkRequested;
    private float nextSearchTime;
    private float nextWorkTime;
    private Transform transSourceWorkPoint;
    private Transform transTargetWorkPoint;
    private Container sourceContainer;
    private CBStandContent targetStand;
    private Container reservedContainer;
    private Container standbyContainer;
    private Transform transStandbyWorkPoint;
    private int standbyRouteIndex = -1;
    private readonly List<EmployeeRouteData> routeDatas = new List<EmployeeRouteData>();
    private int nextRouteIndex;
    private int currentRouteIndex = -1;

    public int EmployeeID => employeeId;
    public EmployeeType Type => employeeType;
    public bool IsInitialized { get; private set; }
    public EmployeeRouteData CurrentRoute { get; private set; }
    public int RouteCount => routeDatas.Count;
    public EWorkState WorkState => workState;

    private void Awake()
    {
        if( movement == null )
            movement = GetComponent<EmployeeMovement>();

        if( inventory == null )
            inventory = GetComponent<Inventory>();
    }

    private void OnEnable()
    {
        if( movement == null )
            return;

        movement.OnArrived += OnArrived;
        movement.OnMoveFailed += OnMoveFailed;
    }

    private void OnDisable()
    {
        if( movement != null )
        {
            movement.OnArrived -= OnArrived;
            movement.OnMoveFailed -= OnMoveFailed;
            movement.StopMove();
        }

        CancelDelivery();
    }

    public void StartWork()
    {
        if( IsInitialized == false || employeeType == EmployeeType.Casher )
            return;

        if( movement == null || inventory == null )
        {
            Debug.LogError( $"직원 이동 또는 인벤토리 컴포넌트가 없습니다. EmployeeID: {employeeId}", this );
            return;
        }

        isWorkRequested = true;
        nextSearchTime = Time.time;
    }

    private void Update()
    {
        if( isWorkRequested == false || IsInitialized == false )
            return;

        if( workState == EWorkState.MoveToStandby || workState == EWorkState.WaitAtStandby )
        {
            if( HasStandbySource() == false || movement == null || movement.isActiveAndEnabled == false )
            {
                CancelDelivery();
                return;
            }

            if( workState == EWorkState.MoveToStandby && movement.IsMoving == false )
            {
                OnMoveFailed();
                return;
            }
        }

        if( workState != EWorkState.Idle && workState != EWorkState.MoveToStandby && workState != EWorkState.WaitAtStandby )
        {
            if( HasCurrentStands() == false || movement == null || movement.isActiveAndEnabled == false )
            {
                CancelDelivery();
                return;
            }

            if( workState == EWorkState.MoveToSource || workState == EWorkState.MoveToTarget )
            {
                if( movement.IsMoving == false )
                    OnMoveFailed();

                return;
            }

            if( Time.time < nextWorkTime )
                return;

            nextWorkTime = Time.time + WORK_TIME;

            if( workState == EWorkState.WaitAtSource )
                ReceiveItem();
            else if( workState == EWorkState.WaitAtTarget )
                DepositItem();

            return;
        }

        if( Time.time < nextSearchTime )
            return;

        nextSearchTime = Time.time + Mathf.Max( 0.1f, searchInterval );

        if( StandManager.Ins == null || movement == null || movement.isActiveAndEnabled == false )
            return;

        if( TrySelectRoute( CanWork ) == false )
        {
            MoveToStandby();
            return;
        }

        standbyContainer = null;
        transStandbyWorkPoint = null;
        standbyRouteIndex = -1;
        workState = EWorkState.MoveToSource;
        movement.MoveTo( transSourceWorkPoint.position );
    }

    private void MoveToStandby()
    {
        // 대기 중인 소스는 유지하되, 작업 가능한 다른 경로는 계속 탐색한다.
        if( HasStandbySource() )
            return;

        for( int i = 0; i < routeDatas.Count; i++ )
        {
            int index = ( nextRouteIndex + i ) % routeDatas.Count;
            var source = StandManager.Ins.GetStandByID( routeDatas[ index ].SourceStandID ) as Container;
            if( source == null || source.EmployeeWorkPoint == null )
                continue;

            standbyContainer = source;
            transStandbyWorkPoint = source.EmployeeWorkPoint;
            standbyRouteIndex = index;
            workState = EWorkState.MoveToStandby;
            movement.MoveTo( transStandbyWorkPoint.position );
            return;
        }
    }

    private bool HasStandbySource()
    {
        if( StandManager.Ins == null || standbyContainer == null || transStandbyWorkPoint == null )
            return false;

        return StandManager.Ins.GetStandByID( standbyContainer.StandId ) as Container == standbyContainer && standbyContainer.EmployeeWorkPoint == transStandbyWorkPoint;
    }

    private bool CanWork( EmployeeRouteData route )
    {
        // 현재 구현 범위는 창고에서 CB 제작대로 재료를 운반하는 경로다.
        var source = StandManager.Ins.GetStandByID( route.SourceStandID ) as Container;
        var target = StandManager.Ins.GetStandByID( route.TargetStandID ) as CBStandContent;
        if( source == null || target == null || source.EmployeeWorkPoint == null || target.EmployeeWorkPoint == null )
            return false;

        string itemId = route.ItmeID.ToString();
        if( source.GetAvailableCount( itemId ) <= 0 || target.GetInputSpace( itemId ) <= 0 || inventory.CanAdd( itemId, 1 ) == false )
            return false;

        sourceContainer = source;
        targetStand = target;
        transSourceWorkPoint = source.EmployeeWorkPoint;
        transTargetWorkPoint = target.EmployeeWorkPoint;
        return true;
    }

    private bool HasCurrentStands()
    {
        if( CurrentRoute == null || StandManager.Ins == null || sourceContainer == null || targetStand == null || transSourceWorkPoint == null || transTargetWorkPoint == null )
            return false;

        return StandManager.Ins.GetStandByID( CurrentRoute.SourceStandID ) as Container == sourceContainer && StandManager.Ins.GetStandByID( CurrentRoute.TargetStandID ) as CBStandContent == targetStand && sourceContainer.EmployeeWorkPoint == transSourceWorkPoint && targetStand.EmployeeWorkPoint == transTargetWorkPoint;
    }

    private void OnArrived()
    {
        if( workState == EWorkState.MoveToStandby )
        {
            if( HasStandbySource() == false )
            {
                CancelDelivery();
                return;
            }

            workState = EWorkState.WaitAtStandby;
            return;
        }

        if( workState != EWorkState.MoveToSource && workState != EWorkState.MoveToTarget )
            return;

        if( HasCurrentStands() == false )
        {
            CancelDelivery();
            return;
        }

        workState = workState == EWorkState.MoveToSource ? EWorkState.WaitAtSource : EWorkState.WaitAtTarget;
        nextWorkTime = Time.time + WORK_TIME;
    }

    private void ReceiveItem()
    {
        string itemId = CurrentRoute.ItmeID.ToString();
        if( targetStand.GetInputSpace( itemId ) <= 0 )
        {
            CancelDelivery();
            return;
        }

        // Inventory変更通知中に無効化されても予約を解放できるよう先に記録する。
        reservedContainer = sourceContainer;
        if( sourceContainer.TryReserveItem( inventory, itemId ) == false )
        {
            CancelDelivery();
            return;
        }

        if( isActiveAndEnabled == false || CurrentRoute == null )
            return;

        workState = EWorkState.MoveToTarget;
        movement.MoveTo( transTargetWorkPoint.position );
    }

    private void DepositItem()
    {
        string itemId = CurrentRoute.ItmeID.ToString();
        if( targetStand.GetInputSpace( itemId ) <= 0 || BackendManager.Ins == null )
            return;

        if( sourceContainer.TryCompleteDelivery( inventory, itemId, () => targetStand.TryDepositInput( inventory, itemId, 1 ) ) == false )
            return;

        reservedContainer = null;
        EndRoute();
        workState = EWorkState.Idle;
        nextSearchTime = Time.time + Mathf.Max( 0.1f, searchInterval );
    }

    private void OnMoveFailed()
    {
        if( workState == EWorkState.MoveToStandby )
        {
            nextRouteIndex = ( standbyRouteIndex + 1 ) % routeDatas.Count;
            CancelDelivery();
            return;
        }

        if( workState != EWorkState.MoveToSource && workState != EWorkState.MoveToTarget )
            return;

        Debug.LogWarning( $"직원 이동 실패. EmployeeID: {employeeId}, RouteID: {CurrentRoute?.RouteID}", this );
        CancelDelivery();
    }

    private void CancelDelivery()
    {
        if( movement != null )
            movement.StopMove();

        var reserved = reservedContainer;
        reservedContainer = null;

        if( reserved != null )
            reserved.CancelReservation( inventory );
        else if( CurrentRoute != null && inventory != null )
            inventory.TryRemove( CurrentRoute.ItmeID.ToString(), 1 );

        EndRoute();
        standbyContainer = null;
        transStandbyWorkPoint = null;
        standbyRouteIndex = -1;
        workState = EWorkState.Idle;
        nextSearchTime = Time.time + Mathf.Max( 0.1f, searchInterval );
    }

    public bool InitData( int itemId )
    {
        // 작업 도중에는 ID나 경로를 교체하지 않는다.
        if( CurrentRoute != null )
            return false;

        if( itemId <= 0 || JsonManager.Ins == null )
            return false;

        if( movement == null )
            movement = GetComponent<EmployeeMovement>();

        if( inventory == null )
            inventory = GetComponent<Inventory>();

        var itemDatas = JsonManager.Ins.GetJson<ItemDataTable>();
        var itemData = itemDatas?.Find( info => info != null && info.itemId == itemId );
        if( itemData == null || itemData.itemType1 != ( int ) EItemType.Employee )
        {
            Debug.LogError( $"직원 아이템 데이터가 올바르지 않습니다. ItemID: {itemId}", this );
            return false;
        }

        var type = ( EmployeeType ) itemData.itemType2;
        if( type == EmployeeType.None || Enum.IsDefined( typeof( EmployeeType ), type ) == false )
        {
            Debug.LogError( $"직원 타입이 올바르지 않습니다. ItemID: {itemId}, Type: {itemData.itemType2}", this );
            return false;
        }

        var routes = new List<EmployeeRouteData>();
        if( type != EmployeeType.Casher )
        {
            var allRoutes = JsonManager.Ins.GetJson<EmployeeRouteData>();
            var routeIds = new HashSet<int>();

            if( allRoutes != null )
            {
                foreach( var route in allRoutes )
                {
                    if( route == null || route.EmployeeType != ( int ) type )
                        continue;

                    if( route.RouteID <= 0 || route.SourceStandID <= 0 || route.TargetStandID <= 0 || route.ItmeID <= 0 || route.SourceStandID == route.TargetStandID || routeIds.Add( route.RouteID ) == false )
                    {
                        Debug.LogError( $"직원 경로 데이터가 올바르지 않습니다. ItemID: {itemId}, RouteID: {route.RouteID}", this );
                        return false;
                    }

                    routes.Add( route );
                }
            }

            if( routes.Count == 0 )
            {
                Debug.LogError( $"직원 운반 경로가 없습니다. ItemID: {itemId}, Type: {type}", this );
                return false;
            }

            routes.Sort( ( left, right ) => left.RouteID.CompareTo( right.RouteID ) );
        }

        if( type != EmployeeType.Casher && ( inventory == null || inventory.SetCarryCapacity( 1, 1 ) == false ) )
        {
            Debug.LogError( $"직원 인벤토리를 초기화할 수 없습니다. EmployeeID: {itemId}", this );
            return false;
        }

        employeeId = itemId;
        employeeType = type;
        routeDatas.Clear();
        routeDatas.AddRange( routes );
        nextRouteIndex = 0;
        currentRouteIndex = -1;
        workState = EWorkState.Idle;
        standbyContainer = null;
        transStandbyWorkPoint = null;
        standbyRouteIndex = -1;
        isWorkRequested = false;
        IsInitialized = true;
        return true;
    }

    // 검사 함수에서 시설 존재 여부, 재고, 투입 가능 여부를 확인한다.
    // 검사 중에는 이동이나 재고 변경을 실행하지 않는다.
    public bool TrySelectRoute( Predicate<EmployeeRouteData> canWork )
    {
        if( IsInitialized == false || CurrentRoute != null || canWork == null || routeDatas.Count == 0 )
            return false;

        for( int i = 0; i < routeDatas.Count; i++ )
        {
            int index = ( nextRouteIndex + i ) % routeDatas.Count;
            var route = routeDatas[ index ];

            if( canWork( route ) == false )
                continue;

            currentRouteIndex = index;
            CurrentRoute = route;
            return true;
        }

        return false;
    }

    // 배달이 끝나거나, 수령 전에 작업을 취소했을 때 호출한다.
    // 물건을 들고 있다면 배달 또는 복구를 마친 뒤 호출해야 한다.
    public void EndRoute()
    {
        if( CurrentRoute == null || reservedContainer != null )
            return;

        nextRouteIndex = ( currentRouteIndex + 1 ) % routeDatas.Count;
        currentRouteIndex = -1;
        CurrentRoute = null;
        transSourceWorkPoint = null;
        transTargetWorkPoint = null;
        sourceContainer = null;
        targetStand = null;
    }
}
