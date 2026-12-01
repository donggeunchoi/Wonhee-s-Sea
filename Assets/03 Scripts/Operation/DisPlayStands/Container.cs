using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

public class Container : MonoBehaviour, StandManager.IEmployeeSource
{
    [Header("시설 ID")]
    [SerializeField]
    private int standID;

    [Header("직원 작업 위치")]
    [SerializeField]
    private Transform transEmployeeWorkPoint;

    [Header("보관 옵션")]
    [SerializeField]
    private int maxCapacity;

    [Header("아이콘 조회")]
    [SerializeField]
    private ItemAssetManager itemAssetManager;

    [Header("UI 프리팹")]
    [SerializeField]
    private FishSlotUI fishSlotPrefab;

    [Header("UI 생성 위치")]
    [SerializeField]
    private Transform content;

    [Header("캔버스 오브젝트")]
    [SerializeField]
    private GameObject visualRoot;

    [Header("플레이어 인벤토리")]
    [SerializeField]
    private Inventory playerInventory;

    [Header("아이템 데이터베이스")]
    [SerializeField]
    private ItemRuntimeDatabase itemRuntimeDatabase;

    private readonly Dictionary<string, FishSlotUI> fishSlots = new Dictionary<string, FishSlotUI>();
    // 직원 소지품은 배달 전까지 창고 재고의 예약 표시로만 사용한다.
    private readonly Dictionary<Inventory, string> dicReservedItems = new Dictionary<Inventory, string>();
    public int StandId => standID;
    public Transform EmployeeWorkPoint => transEmployeeWorkPoint;
    public EOperationStandType Type => EOperationStandType.Storage;

    // 창고는 제작 작업을 진행하지 않으므로 대기 상태와 진행률은 고정한다.
    public bool IsBusy => false;
    public float progress => 0f;

    private void Start()
    {
        InitializeItemDatabase();
        InitializeSlots();
        SubscribeContainerEvent();

        if (StandManager.Ins == null)
        {
            Debug.LogError($"창고를 등록할 StandManager가 없습니다. StandID: {standID}", this);
            return;
        }

        StandManager.Ins.Register(this);
    }

    private void InitializeItemDatabase()
    {
        var items = JsonManager.Ins.GetJson<ItemDataTable>();

        if (items == null || items.Count == 0)
        {
            Debug.LogError("ItemDataTable 데이터가 없습니다.");
            return;
        }

        if (itemRuntimeDatabase == null)
        {
            Debug.LogError("ItemRuntimeDatabase가 연결되지 않았습니다.");
            return;
        }

        itemRuntimeDatabase.SetItems(items);
    }

    private void InitializeSlots()
    {
        ClearSlots();

        if (UserManager.Ins == null || UserManager.Ins.userInfo == null)
        {
            Debug.LogError("UserManager 또는 userInfo가 없습니다.");
            return;
        }

        var userInfo = UserManager.Ins.userInfo;
        InitializeSlots( userInfo.fishContainer );
        InitializeSlots( userInfo.ingredientContainer );
    }

    private void InitializeSlots( Dictionary<string, int> items )
    {
        if( items == null )
            return;

        foreach( var item in items )
        {
            string itemId = RemoveDungeonPrefix( item.Key );
            if( item.Value <= 0 || GetContainer( itemId ) != items )
                continue;

            CreateOrUpdateSlot( itemId, item.Value );
        }
    }

    private void SubscribeContainerEvent()
    {
        if (BackendManager.Ins == null)
        {
            Debug.LogError("BackendManager가 없습니다.");
            return;
        }

        BackendManager.Ins.OnTossFish.AsObservable().Subscribe( OnContainerItemAdded ).AddTo(this);
    }

    private void OnContainerItemAdded( string itemId )
    {
        RefreshSlot( RemoveDungeonPrefix( itemId ) );
    }

    private Dictionary<string, int> GetContainer( string itemId )
    {
        var userInfo = UserManager.Ins?.userInfo;
        var data = itemRuntimeDatabase?.Get( itemId );
        if( userInfo == null || data == null )
            return null;

        if( data.itemType == EItemType.Fish )
            return userInfo.fishContainer;

        if( data.itemType == EItemType.Ingredient && data.ingredientType == EIngredientType.Rawrice )
            return userInfo.ingredientContainer;

        return null;
    }

    private void CreateOrUpdateSlot(string fishId, int fishCount)
    {
        if (fishSlotPrefab == null || content == null)
        {
            Debug.LogError("FishSlotUI 프리팹 또는 Content가 연결되지 않았습니다.");
            return;
        }

        if (itemAssetManager == null)
        {
            Debug.LogError("ItemAssetManager가 연결되지 않았습니다.");
            return;
        }

        Sprite fishSprite = itemAssetManager.GetIcon(fishId);

        if (fishSprite == null)
            Debug.LogWarning($"창고 아이템 아이콘을 찾지 못했습니다. ID={fishId}");

        if (!fishSlots.TryGetValue(fishId, out FishSlotUI slot) || slot == null)
        {
            slot = Instantiate(fishSlotPrefab, content);
            fishSlots[fishId] = slot;
        }

        slot.FirstInit(fishSprite, fishId, fishCount, ReceiveItem);
    }

    public int GetAvailableCount( string itemId )
    {
        var items = GetContainer( itemId );
        if( items == null || items.TryGetValue( "D" + itemId, out int count ) == false )
            return 0;

        foreach( var reserved in dicReservedItems )
        {
            if( reserved.Value == itemId )
                count--;
        }

        return Mathf.Max( 0, count );
    }

    public bool TryReserveItem( Inventory inventory, string itemId )
    {
        if( inventory == null || string.IsNullOrEmpty( itemId ) || dicReservedItems.ContainsKey( inventory ) )
            return false;

        if( GetAvailableCount( itemId ) <= 0 || inventory.CanAdd( itemId, 1 ) == false )
            return false;

        dicReservedItems.Add( inventory, itemId );

        if( inventory.TryAdd( itemId, 1 ) == false )
        {
            dicReservedItems.Remove( inventory );
            return false;
        }

        RefreshSlot( itemId );
        return true;
    }

    public void CancelReservation( Inventory inventory )
    {
        if( inventory == null || dicReservedItems.TryGetValue( inventory, out string itemId ) == false )
            return;

        dicReservedItems.Remove( inventory );
        inventory.TryRemove( itemId, 1 );
        RefreshSlot( itemId );
    }

    // 목적지 투입이 성공한 경우에만 창고 차감 확정 및 저장을 수행한다.
    public bool TryCompleteDelivery( Inventory inventory, string itemId, Func<bool> deposit )
    {
        if( inventory == null || deposit == null || BackendManager.Ins == null || dicReservedItems.TryGetValue( inventory, out string reservedItemId ) == false || reservedItemId != itemId )
            return false;

        var items = GetContainer( itemId );
        string key = "D" + itemId;
        if( items == null || items.TryGetValue( key, out int count ) == false || count <= 0 || inventory.CountOf( itemId ) != 1 )
            return false;

        if( count == 1 )
            items.Remove( key );
        else
            items[ key ] = count - 1;

        dicReservedItems.Remove( inventory );

        if( deposit() == false )
        {
            items.TryGetValue( key, out int remainCount );
            items[ key ] = remainCount + 1;
            dicReservedItems[ inventory ] = itemId;
            return false;
        }

        RefreshSlot( itemId );
        BackendManager.Ins.SaveData();
        return true;
    }

    private void ReceiveItem( string itemId )
    {
        if( playerInventory == null )
        {
            Debug.LogWarning( "Player Inventory가 연결되지 않았습니다." );
            return;
        }

        var items = GetContainer( itemId );
        string key = "D" + itemId;
        if( items == null || items.TryGetValue( key, out int count ) == false || count <= 0 )
        {
            RemoveSlot( itemId );
            return;
        }

        if( GetAvailableCount( itemId ) <= 0 )
            return;

        if( count == 1 )
            items.Remove( key );
        else
            items[ key ] = count - 1;

        if( playerInventory.TryAdd( itemId, 1 ) == false )
        {
            items[ key ] = count;
            Debug.LogWarning( $"인벤토리에 창고 아이템을 추가하지 못했습니다. ID={itemId}" );
            return;
        }

        RefreshSlot( itemId );
        BackendManager.Ins.SaveData();
    }

    private void RefreshSlot( string itemId )
    {
        var items = GetContainer( itemId );
        if( items == null || items.TryGetValue( "D" + itemId, out int count ) == false || count <= 0 )
        {
            RemoveSlot( itemId );
            return;
        }

        CreateOrUpdateSlot( itemId, GetAvailableCount( itemId ) );
    }

    private void RemoveSlot(string fishId)
    {
        if (!fishSlots.TryGetValue(fishId, out FishSlotUI slot))
            return;

        if (slot != null)
            Destroy(slot.gameObject);

        fishSlots.Remove(fishId);
    }

    private void OnDestroy()
    {
        if (StandManager.Ins != null)
            StandManager.Ins.Unregister(this);
    }

    private void ClearSlots()
    {
        foreach (KeyValuePair<string, FishSlotUI> fishSlot in fishSlots)
        {
            if (fishSlot.Value != null)
                Destroy(fishSlot.Value.gameObject);
        }

        fishSlots.Clear();
    }

    private string RemoveDungeonPrefix(string fishKey)
    {
        if (string.IsNullOrEmpty(fishKey))
            return string.Empty;

        if (fishKey.StartsWith("D", StringComparison.Ordinal))
            return fishKey.Substring(1);

        return fishKey;
    }

    public void Interact(StandManager.StandContext context)
    {
        Interact();
    }

    public void Interact()
    {
        SetVisualActive(true);
    }

    public void SetVisualActive(bool active)
    {
        if (visualRoot != null)
            visualRoot.SetActive(active);
    }
}
