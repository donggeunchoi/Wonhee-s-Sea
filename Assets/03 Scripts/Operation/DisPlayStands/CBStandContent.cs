using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CBStandContent : MonoBehaviour, StandManager.IEmployeeSource, StandManager.IEmployeeTarget
{
    [Header("스텐드ID")]
    [SerializeField]
    int standID;

    [Header("시설 타입")]
    [SerializeField]
    private EOperationStandType standType;

    [Header("직원 작업 위치")]
    [SerializeField]
    private Transform transEmployeeWorkPoint;

    public int StandId => standID;
    public Transform EmployeeWorkPoint => transEmployeeWorkPoint;
    public EOperationStandType Type => standType;
    public bool IsBusy => isProcessing;

    // 현재 제작 진행률 계산은 구현하지 않은 상태다.
    public float progress => 0f;

    [Header("출력 표시 - 월드 오브젝트 쌓기")]
    [SerializeField] private bool useWorldStack = true;
    [SerializeField] private int worldMaxVisible;

    [Header("출력 보관")]
    [SerializeField] private int maxOutputCapacity;
    [SerializeField] private bool autoPickupIfPossible = false;
    [SerializeField] private bool autoContinueIfHasInput = true;

    [Header("아이템 프리팹 조회용")]
    [SerializeField] private ItemAssetManager itemAssetManager;

    [Header("재료 이미지")]
    [SerializeField]
    Image imgItem;
    [SerializeField]
    Transform worldStackRoot;

    private int maxInputCraftCount = 5; //제작 횟수 기준 - 재료 대기 용량

    StandData standData = null;
    StandRecipeData standRecipeData = null;
    List<StandRecipeInputData> recipeInputDatas = new List<StandRecipeInputData>();

    private bool isProcessing = false;

    // 입력 버퍼 : itemId -> count
    private Dictionary<string, int> inputBuffer = new Dictionary<string, int>();

    // 출력 적재 정보
    private string outputItemId;
    private int outputStockCount = 0;

    private Inventory lastInventory;
    private readonly Dictionary<Inventory, string> dicReservedOutputs = new Dictionary<Inventory, string>();

    // 월드 스택용 풀
    private readonly List<Image> pooled = new List<Image>();
    private Sprite cachedPrefab;

    void Awake()
    {
        FirstInit();
    }

    private void Start()
    {
        if( standRecipeData == null )
            return;

        if (StandManager.Ins == null)
        {
            Debug.LogError($"제작대를 등록할 StandManager가 없습니다. StandID: {standID}", this);
            return;
        }

        StandManager.Ins.Register(this);
        //데이터값 잘 들어가고 있음.
        // Debug.LogWarning($"스텐드 ID : {standData.standId}, 이름 : {standData.name}");
    }

    void FirstInit()
    {
        //데이터 캐싱해놓기.
        var recipeDatas = JsonManager.Ins.GetJson<StandRecipeData>();
        if (recipeDatas == null)
            return;

        standRecipeData = recipeDatas.Find(info => info.standId == standID);
        if (standRecipeData == null)
        {
            Debug.LogWarning($"[CBStandContent] StandRecipeData에 standID 없음: {standID}", this);
            return;
        }

        var inputDatas = JsonManager.Ins.GetJson<StandRecipeInputData>();
        if (inputDatas == null)
            return;

        recipeInputDatas = inputDatas.FindAll(info => info.recipeId == standRecipeData.recipeId);
        if(recipeInputDatas == null)
        {
            Debug.LogWarning($"[CBStandContent] StandRecipeData에 standID 없음: {standID}", this);
            return;
        }
    }

    public void Interact(Inventory inv)
    {
        if (inv == null)
            return;

        if ( standRecipeData == null)
        {
            Debug.LogWarning($"[CBStandContent] 초기화가 완료되지 않아 Interact 불가. standID={standID}", this);
            return;
        }

        lastInventory = inv;

        // 1. 완성품이 쌓여있으면 우선 회수
        if (!string.IsNullOrEmpty(outputItemId) && outputStockCount > 0)
        {
            TryPickupOutput(inv);
        }

        // 2. 인벤토리에서 재료를 버퍼로 이동
        DepositInputFromInventory(inv);

        TryStartProcess();
    }

    public int GetInputSpace( string itemId )
    {
        if( standRecipeData == null || string.IsNullOrEmpty( itemId ) || recipeInputDatas == null )
            return 0;

        foreach( var req in recipeInputDatas )
        {
            if( req == null || req.inputItemId1 <= 0 || req.inputCount <= 0 || req.inputItemId1.ToString() != itemId )
                continue;

            return Mathf.Max( 0, req.inputCount * Mathf.Max( 1, maxInputCraftCount ) - GetBufferedCount( itemId ) );
        }

        return 0;
    }

    // 완성품을 회수하지 않고 지정된 재료만 투입한다.
    public bool TryDepositInput( Inventory inventory, string itemId, int amount )
    {
        if( inventory == null || amount <= 0 || GetInputSpace( itemId ) < amount || inventory.Has( itemId, amount ) == false )
            return false;

        // Inventory 변경 알림 전에 시설의 재료 수량을 반영한다.
        AddToBuffer( itemId, amount );

        if( inventory.TryRemove( itemId, amount ) == false )
        {
            inputBuffer[ itemId ] -= amount;
            return false;
        }

        TryStartProcess();
        return true;
    }

    private void TryStartProcess()
    {
        if( isProcessing || CanConsumeInputForOneCraft() == false )
            return;

        ConsumeInputForOneCraft();
        StartCoroutine( CoProcess() );
    }

    private void DepositInputFromInventory(Inventory inv)
    {
        if (inv == null)
            return;

        if (recipeInputDatas == null || recipeInputDatas.Count == 0)
            return;

        for (int i = 0; i < recipeInputDatas.Count; i++)
        {
            var req = recipeInputDatas[i];

            if (req.inputItemId1 <= 0 || req.inputCount <= 0)
                continue;

            string itemId = req.inputItemId1.ToString();
            int buffered = GetBufferedCount(itemId);
            int capacity = req.inputCount * Mathf.Max(1, maxInputCraftCount);
            int space = capacity - buffered;

            if (space <= 0)
                continue;

            int have = inv.CountOf(itemId);

            if (have <= 0)
                continue;

            // 한 번 호출할 때 최대 1회 제작분만 투입한다.
            int toMove = Mathf.Min(have, Mathf.Min(req.inputCount, space));

            if (inv.TryRemove(itemId, toMove))
                AddToBuffer(itemId, toMove);
        }
    }

    private void AddToBuffer(string itemId, int add)
    {
        if (string.IsNullOrEmpty(itemId) || add <= 0)
            return;

        if (inputBuffer.ContainsKey(itemId))
            inputBuffer[itemId] += add;
        else
            inputBuffer[itemId] = add;
    }

    private int GetBufferedCount(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return 0;

        if (inputBuffer.TryGetValue(itemId, out int value))
            return value;

        return 0;
    }

    private bool CanConsumeInputForOneCraft()
    {
        if (standRecipeData == null)
            return false;

        if (recipeInputDatas == null || recipeInputDatas.Count == 0)
            return false;

        if (string.IsNullOrEmpty(standRecipeData.outputItemId.ToString()))
            return false;

        if (outputStockCount >= maxOutputCapacity)
            return false;

        for (int i = 0; i < recipeInputDatas.Count; i++)
        {
            var req = recipeInputDatas[i];

            if (string.IsNullOrEmpty(req.inputItemId1.ToString()) || req.inputCount <= 0)
                continue;

            int buffered = GetBufferedCount(req.inputItemId1.ToString());
            if (buffered < req.inputCount)
                return false;
        }

        return true;
    }

    private void ConsumeInputForOneCraft()
    {
        if (recipeInputDatas == null || recipeInputDatas.Count == 0)
            return;

        for (int i = 0; i < recipeInputDatas.Count; i++)
        {
            var req = recipeInputDatas[i];

            if (string.IsNullOrEmpty(req.inputItemId1.ToString()) || req.inputCount <= 0)
                continue;

            inputBuffer[req.inputItemId1.ToString()] -= req.inputCount;

            if (inputBuffer[req.inputItemId1.ToString()] <= 0)
                inputBuffer.Remove(req.inputItemId1.ToString());
        }
    }

    private IEnumerator CoProcess()
    {
        isProcessing = true;

        float processTime = Mathf.Max(0f, standRecipeData.ProcessTime);
        yield return new WaitForSeconds(processTime);

        outputItemId = standRecipeData.outputItemId.ToString();

        if (!string.IsNullOrEmpty(outputItemId) && standRecipeData.outputCount > 0)
        {
            int canStore = Mathf.Max(0, maxOutputCapacity - outputStockCount);
            int add = Mathf.Min(canStore, standRecipeData.outputCount);
            outputStockCount += add;
        }

        isProcessing = false;

        if (autoPickupIfPossible && lastInventory != null && !string.IsNullOrEmpty(outputItemId) && outputStockCount > 0)
            TryPickupOutput(lastInventory);

        RefreshOutputVisual();

        if (autoContinueIfHasInput && !isProcessing && CanConsumeInputForOneCraft())
        {
            ConsumeInputForOneCraft();
            StartCoroutine(CoProcess());
        }
    }

    private void TryPickupOutput(Inventory inv)
    {
        if (inv == null)
            return;

        if (string.IsNullOrEmpty(outputItemId) || outputStockCount <= 0)
            return;

        while( GetAvailableCount( outputItemId ) > 0 )
        {
            outputStockCount--;
            bool ok = inv.TryAdd(outputItemId, 1);
            if (!ok)
            {
                outputStockCount++;
                break;
            }
        }

        if (outputStockCount < 0)
            outputStockCount = 0;

        RefreshOutputVisual();
        TryStartProcess();
    }

    public int GetAvailableCount( string itemId )
    {
        if( string.IsNullOrEmpty( itemId ) || outputItemId != itemId )
            return 0;

        return Mathf.Max( 0, outputStockCount - dicReservedOutputs.Count );
    }

    public bool TryReserveItem( Inventory inventory, string itemId )
    {
        if( inventory == null || dicReservedOutputs.ContainsKey( inventory ) || GetAvailableCount( itemId ) <= 0 || inventory.CanAdd( itemId, 1 ) == false )
            return false;

        dicReservedOutputs.Add( inventory, itemId );

        if( inventory.TryAdd( itemId, 1 ) == false )
        {
            dicReservedOutputs.Remove( inventory );
            return false;
        }

        RefreshOutputVisual();
        return true;
    }

    public void CancelReservation( Inventory inventory )
    {
        if( inventory == null || dicReservedOutputs.TryGetValue( inventory, out string itemId ) == false )
            return;

        dicReservedOutputs.Remove( inventory );
        inventory.TryRemove( itemId, 1 );
        RefreshOutputVisual();
    }

    public bool TryCompleteDelivery( Inventory inventory, string itemId, Func<bool> deposit )
    {
        if( inventory == null || deposit == null || BackendManager.Ins == null || dicReservedOutputs.TryGetValue( inventory, out string reservedItemId ) == false || reservedItemId != itemId )
            return false;

        if( outputItemId != itemId || outputStockCount <= 0 || inventory.CountOf( itemId ) != 1 )
            return false;

        outputStockCount--;
        dicReservedOutputs.Remove( inventory );

        if( deposit() == false )
        {
            outputStockCount++;
            dicReservedOutputs[ inventory ] = itemId;
            return false;
        }

        RefreshOutputVisual();
        TryStartProcess();
        BackendManager.Ins.SaveData();
        return true;
    }

    private void RefreshOutputVisual()
    {
        if (!useWorldStack)
            return;

        if (worldStackRoot == null)
        {
            SetPoolActiveCount(0);
            return;
        }

        if (string.IsNullOrEmpty(outputItemId) || outputStockCount <= 0)
        {
            SetPoolActiveCount(0);
            return;
        }

        if (itemAssetManager == null)
        {
            Debug.LogWarning("[CTStandContent] itemAssetManager가 연결되지 않음", this);
            SetPoolActiveCount(0);
            return;
        }

        var prefabsprite = itemAssetManager.GetIcon(outputItemId);
        if (prefabsprite == null)
        {
            Debug.LogWarning($"[CTStandContent] output prefab 없음. itemId={outputItemId}", this);
            SetPoolActiveCount(0);
            return;
        }

        if (cachedPrefab != prefabsprite)
        {
            ClearPool();
            cachedPrefab = prefabsprite;
        }

        int visible = Mathf.Clamp( GetAvailableCount( outputItemId ), 0, worldMaxVisible );

        EnsurePool(prefabsprite, visible);
        SetPoolActiveCount(visible);
    }

    public void Interact(StandManager.StandContext context)
    {
        if (context == null || context.inventory == null)
            return;

        Interact(context.inventory);
    }

    private void OnDestroy()
    {
        if (StandManager.Ins != null)
            StandManager.Ins.Unregister(this);
    }

    private void EnsurePool(Sprite sprite, int needCount)
    {
        if (pooled.Count >= needCount)
            return;

        int toCreate = needCount - pooled.Count;
        for (int i = 0; i < toCreate; i++)
        {
            Image image = Instantiate(imgItem, worldStackRoot);
            image.sprite = sprite;
            image.gameObject.SetActive(false);

            pooled.Add(image);
        }
    }

    private void SetPoolActiveCount(int activeCount)
    {
        for (int i = 0; i < pooled.Count; i++)
        {
            if (pooled[i] == null)
                continue;

            bool active = i < activeCount;
            pooled[i].gameObject.SetActive(active);
        }
    }

    private void ClearPool()
    {
        for (int i = 0; i < pooled.Count; i++)
        {
            if (pooled[i] != null)
                Destroy(pooled[i]);
        }

        pooled.Clear();
    }

    // 디버그 / 외부 조회용
    public bool IsProcessing => isProcessing;
    public int OutputStockCount => outputStockCount;
    public string OutputItemId => outputItemId;
    public int StandID => standID;   

    [ContextMenu( "Debug/Log Pickup State" )]
    private void LogPickupState()
    {
        string itemId = string.IsNullOrEmpty( outputItemId ) ? standRecipeData?.outputItemId.ToString() : outputItemId;
        Debug.Log( $"[PICKUP] StandID:{standID}, Active:{isActiveAndEnabled}, Recipe:{standRecipeData != null}, Processing:{isProcessing}, OutputID:{outputItemId}, Stock:{outputStockCount}, Reserved:{dicReservedOutputs.Count}, Available:{GetAvailableCount( itemId )}", this );

        foreach( var reserved in dicReservedOutputs )
        {
            string owner = reserved.Key != null ? reserved.Key.name : "Destroyed Inventory";
            Debug.Log( $"[PICKUP] Reservation Owner:{owner}, ItemID:{reserved.Value}", this );
        }

        foreach( var inventory in FindObjectsOfType<Inventory>() )
        {
            if( inventory.GetComponent<CustomerNPC>() != null )
                continue;

            var employee = inventory.GetComponent<Employee>();
            string role = employee != null ? $"EmployeeID:{employee.EmployeeID}, State:{employee.WorkState}, Route:{employee.CurrentRoute?.RouteID}" : "Player/Other";
            Debug.Log( $"[PICKUP] Owner:{inventory.name}, {role}, {inventory.GetPickupDebugInfo( itemId )}", inventory );
        }
    }
}
