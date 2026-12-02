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
    private StandManager.IEmployeeSource sourceStand;
    private StandManager.IEmployeeTarget targetStand;
    private StandManager.IEmployeeSource reservedSource;
    private StandManager.IEmployeeSource standbySource;
    private Transform transStandbyWorkPoint;
    private int standbyRouteIndex = -1;
    private readonly List<EmployeeRouteData> routeDatas = new List<EmployeeRouteData>();
    private int nextRouteIndex;
    private int currentRouteIndex = -1;
    private CheckoutStand checkoutStand;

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

        if( checkoutStand != null )
            checkoutStand.ReleaseCashier( this );

        CancelDelivery();
    }

    public void StartWork( CheckoutStand checkout = null )
    {
        if( IsInitialized == false )
            return;

        if( movement == null || ( employeeType != EmployeeType.Casher && inventory == null ) )
        {
            Debug.LogError( $"직원 이동 또는 인벤토리 컴포넌트가 없습니다. EmployeeID: {employeeId}", this );
            return;
        }

        if( employeeType == EmployeeType.Casher )
        {
            if( checkout == null )
            {
                Debug.LogWarning( $"판매 직원 계산대가 연결되지 않았습니다. EmployeeID: {employeeId}", this );
                return;
            }

            checkoutStand = checkout;
        }

        isWorkRequested = true;
        nextSearchTime = Time.time;
    }

    private void Update()
    {
        if( isWorkRequested == false || IsInitialized == false )
            return;

        if( employeeType == EmployeeType.Casher )
        {
            UpdateCashier();
            return;
        }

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

        standbySource = null;
        transStandbyWorkPoint = null;
        standbyRouteIndex = -1;
        workState = EWorkState.MoveToSource;
        movement.MoveTo( transSourceWorkPoint.position );
    }

    private void UpdateCashier()
    {
        if( checkoutStand == null || !checkoutStand.isActiveAndEnabled ||
            movement == null || !movement.isActiveAndEnabled )
        {
            if( workState == EWorkState.MoveToCheckout || workState == EWorkState.ServeAtCheckout )
                ReleaseCheckout();
            return;
        }

        if( workState == EWorkState.MoveToCheckout )
        {
            if( !movement.IsMoving )
                ReleaseCheckout();
            return;
        }

        if( workState == EWorkState.ServeAtCheckout || Time.time < nextSearchTime )
            return;

        nextSearchTime = Time.time + Mathf.Max( 0.1f, searchInterval );
        if( !checkoutStand.TryAssignCashier( this ) )
            return;

        workState = EWorkState.MoveToCheckout;
        movement.MoveTo( checkoutStand.CashierPosition );
    }

    private void ReleaseCheckout()
    {
        if( checkoutStand != null )
            checkoutStand.ReleaseCashier( this );
        if( movement != null )
            movement.StopMove();

        workState = EWorkState.Idle;
        nextSearchTime = Time.time + Mathf.Max( 0.1f, searchInterval );
    }

    internal bool TryProcessPayment( CheckoutStand checkout, int gold )
    {
        if( !isActiveAndEnabled || workState != EWorkState.ServeAtCheckout ||
            checkoutStand != checkout || movement == null || !movement.isActiveAndEnabled )
            return false;

        return UserManager.Ins != null && UserManager.Ins.TryAddGold( gold );
    }

    private void MoveToStandby()
    {
        // 대기 중인 소스는 유지하되, 작업 가능한 다른 경로는 계속 탐색한다.
        if( HasStandbySource() )
            return;

        for( int i = 0; i < routeDatas.Count; i++ )
        {
            int index = ( nextRouteIndex + i ) % routeDatas.Count;
            var source = StandManager.Ins.GetStandByID( routeDatas[ index ].SourceStandID ) as StandManager.IEmployeeSource;
            if( source == null || source.EmployeeWorkPoint == null )
                continue;

            standbySource = source;
            transStandbyWorkPoint = source.EmployeeWorkPoint;
            standbyRouteIndex = index;
            workState = EWorkState.MoveToStandby;
            movement.MoveTo( transStandbyWorkPoint.position );
            return;
        }
    }

    private bool HasStandbySource()
    {
        if( StandManager.Ins == null || standbySource == null || transStandbyWorkPoint == null )
            return false;

        return StandManager.Ins.GetStandByID( standbySource.StandId ) as StandManager.IEmployeeSource == standbySource && standbySource.EmployeeWorkPoint == transStandbyWorkPoint;
    }

    private bool CanWork( EmployeeRouteData route )
    {
        // 출발 시설의 예약 수령과 목적 시설의 재료 투입 가능 여부를 함께 확인한다.
        var source = StandManager.Ins.GetStandByID( route.SourceStandID ) as StandManager.IEmployeeSource;
        var target = StandManager.Ins.GetStandByID( route.TargetStandID ) as StandManager.IEmployeeTarget;
        if( source == null || target == null || source.EmployeeWorkPoint == null || target.EmployeeWorkPoint == null )
            return false;

        string itemId = route.ItmeID.ToString();
        if( source.GetAvailableCount( itemId ) <= 0 || target.GetInputSpace( itemId ) <= 0 || inventory.CanAdd( itemId, 1 ) == false )
            return false;

        sourceStand = source;
        targetStand = target;
        transSourceWorkPoint = source.EmployeeWorkPoint;
        transTargetWorkPoint = target.EmployeeWorkPoint;
        return true;
    }

    private bool HasCurrentStands()
    {
        if( CurrentRoute == null || StandManager.Ins == null || sourceStand == null || targetStand == null || transSourceWorkPoint == null || transTargetWorkPoint == null )
            return false;

        return StandManager.Ins.GetStandByID( CurrentRoute.SourceStandID ) as StandManager.IEmployeeSource == sourceStand && StandManager.Ins.GetStandByID( CurrentRoute.TargetStandID ) as StandManager.IEmployeeTarget == targetStand && sourceStand.EmployeeWorkPoint == transSourceWorkPoint && targetStand.EmployeeWorkPoint == transTargetWorkPoint;
    }

    private void OnArrived()
    {
        if( workState == EWorkState.MoveToCheckout )
        {
            workState = EWorkState.ServeAtCheckout;
            return;
        }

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

        // Inventory 변경 알림 중 비활성화되더라도 예약을 해제할 수 있도록 먼저 기록한다.
        reservedSource = sourceStand;
        if( sourceStand.TryReserveItem( inventory, itemId ) == false )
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

        if( sourceStand.TryCompleteDelivery( inventory, itemId, () => targetStand.TryDepositInput( inventory, itemId, 1 ) ) == false )
            return;

        reservedSource = null;
        EndRoute();
        workState = EWorkState.Idle;
        nextSearchTime = Time.time + Mathf.Max( 0.1f, searchInterval );
    }

    private void OnMoveFailed()
    {
        if( workState == EWorkState.MoveToCheckout )
        {
            ReleaseCheckout();
            return;
        }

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

        var reserved = reservedSource;
        reservedSource = null;

        if( ( reserved as MonoBehaviour ) != null )
            reserved.CancelReservation( inventory );
        else if( CurrentRoute != null && inventory != null )
            inventory.TryRemove( CurrentRoute.ItmeID.ToString(), 1 );

        EndRoute();
        standbySource = null;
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
        standbySource = null;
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
        if( CurrentRoute == null || reservedSource != null )
            return;

        nextRouteIndex = ( currentRouteIndex + 1 ) % routeDatas.Count;
        currentRouteIndex = -1;
        CurrentRoute = null;
        transSourceWorkPoint = null;
        transTargetWorkPoint = null;
        sourceStand = null;
        targetStand = null;
    }
}
