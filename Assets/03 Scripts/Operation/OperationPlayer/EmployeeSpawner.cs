using System.Collections;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

public class EmployeeSpawner : MonoBehaviour
{
    [Header("직원 오브젝트")]
    [SerializeField]
    Employee employeePrefab;

    [Header("생성할 부모오브젝트")]
    [SerializeField]
    Transform transEmployeeGroup;

    [Header("직원 생성 위치")]
    [SerializeField]
    Transform transSpawnPoint;

    [Header("직원 전용 길찾기")]
    [SerializeField]
    PathFinding pathFinding;

    [Header("판매 직원 계산대")]
    [SerializeField] CheckoutStand checkoutStand;

    private readonly Dictionary<int, List<Employee>> dicEmployees = new Dictionary<int, List<Employee>>();
    private ItemAssetManager itemAssetManager;

    private void Start()
    {
        itemAssetManager = FindObjectOfType<ItemAssetManager>();
        if( UserManager.Ins == null || employeePrefab == null || transSpawnPoint == null || pathFinding == null || pathFinding.gridManager == null || itemAssetManager == null )
        {
            Debug.LogError( "직원 생성 설정을 확인해주세요. UserManager, 직원 프리팹, 생성 위치, 직원 길찾기, GridManager 및 ItemAssetManager가 필요합니다.", this );
            enabled = false;
            return;
        }

        UserManager.Ins.OnRefreshEmployee.AsObservable().Subscribe( _ =>
        {
            ReflashData();
        } ).AddTo( this );

        // LoginManager에서 서버 데이터와 차트 로딩을 마친 뒤 경영씬에 진입한다.
        // 이미 보유한 직원도 구매 이벤트를 기다리지 않고 생성한다.
        ReflashData();
    }

    void ReflashData()
    {
        var equipInfo = UserManager.Ins.equipInfo;
        if (equipInfo == null || equipInfo.haveEmploies == null)
            return;

        foreach (var info in equipInfo.haveEmploies)
        {
            if (info.Value <= 0)
                continue;

            if (info.Key == null || info.Key.StartsWith("D") == false || int.TryParse(info.Key.Substring(1), out int employeeId) == false || employeeId <= 0)
            {
                Debug.LogError($"직원 보유 Key가 올바르지 않습니다. Key: {info.Key}", this);
                continue;
            }

            if (dicEmployees.TryGetValue(employeeId, out List<Employee> employees) == false)
            {
                employees = new List<Employee>();
                dicEmployees.Add(employeeId, employees);
            }

            employees.RemoveAll(employee => employee == null);

            while (employees.Count < info.Value)
            {
                if (TryCreateEmployee(employeeId, out Employee employee) == false)
                    break;

                employees.Add(employee);
            }
        }
    }

    private bool TryCreateEmployee( int employeeId, out Employee employee )
    {
        employee = Instantiate( employeePrefab, transSpawnPoint.position, transSpawnPoint.rotation, transEmployeeGroup );
        if( employee == null )
        {
            Debug.LogError( $"직원 생성에 실패했습니다. EmployeeID: {employeeId}", this );
            return false;
        }

        if( employee.TryGetComponent( out EmployeeMovement movement ) == false )
        {
            Debug.LogError( $"직원 프리팹에 EmployeeMovement가 없습니다. EmployeeID: {employeeId}", this );
            employee.gameObject.SetActive( false );
            Destroy( employee.gameObject );
            employee = null;
            return false;
        }

        movement.InitData( pathFinding );

        if( employee.TryGetComponent( out Inventory inventory ) == false )
        {
            Debug.LogError( $"직원 프리팹에 Inventory가 없습니다. EmployeeID: {employeeId}", this );
            employee.gameObject.SetActive( false );
            Destroy( employee.gameObject );
            employee = null;
            return false;
        }

        inventory.SetItemAssetManager( itemAssetManager );

        if( employee.InitData( employeeId ) == false )
        {
            employee.gameObject.SetActive( false );
            Destroy( employee.gameObject );
            employee = null;
            return false;
        }

        employee.gameObject.SetActive( true );
        employee.StartWork( checkoutStand );
        return true;
    }
}
