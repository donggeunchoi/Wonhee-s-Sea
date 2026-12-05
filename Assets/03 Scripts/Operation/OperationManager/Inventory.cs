using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct ItemStack
{
    public string itemId;
    public int count;

    public bool IsEmpty => string.IsNullOrEmpty(itemId) || count <= 0;

    public void Clear()
    {
        itemId = null;
        count = 0;
    }
}

public class Inventory : MonoBehaviour
{
    [Header("아이템 프리팹 조회용")]
    [SerializeField] private ItemAssetManager itemAssetManager;

    [Header("시작시 가지게 될 슬롯 개수(=수용량)")]
    [SerializeField] private int startSlot = 10;

    [Header("머리 위 기준점")]
    [SerializeField] private Transform stackRoot;

    [Header("스택 간격(프리팹 1개당 올라갈 높이)")]
    [SerializeField] private float offsetY;

    [Header("머리위에 표시할지 여부")]
    [SerializeField] private bool useHeadStackVisual;

    [Header("기본 최대 스택 수")]
    [SerializeField] private int defaultMaxStack;

    public event Action OnChange;

    public List<ItemStack> Slots { get; private set; } = new List<ItemStack>();

    [Serializable]
    private class VisualEntry
    {
        public string itemId;
        public GameObject obj;
    }

    [Header("디버그: 머리 위에 쌓인 리스트(런타임 확인용)")]
    [SerializeField] private List<VisualEntry> visualStack = new List<VisualEntry>();

    public int Capacity => Slots.Count;
    public int VisualCount => visualStack.Count;

    public void SetItemAssetManager( ItemAssetManager assetManager )
    {
        if( assetManager == null || itemAssetManager == assetManager )
            return;

        itemAssetManager = assetManager;
        SyncVisualFromSlots();
    }

    public string GetPickupDebugInfo( string itemId )
    {
        int totalCount = 0;
        foreach( var slot in Slots )
        {
            if( slot.IsEmpty == false )
                totalCount += slot.count;
        }

        return $"Slots:{Slots.Count}, MaxStack:{defaultMaxStack}, Total:{totalCount}, ItemCount:{CountOf( itemId )}, CanAdd:{CanAdd( itemId, 1 )}, VisualCount:{VisualCount}, ShowVisual:{useHeadStackVisual}, AssetManager:{itemAssetManager != null}, StackRoot:{stackRoot != null}";
    }

    private void Awake()
    {
        Slots = new List<ItemStack>(startSlot);
        // defaultMaxStack = UserManager.Ins.userInfo.maxCarryCount;

        for (int i = 0; i < startSlot; i++)
            Slots.Add(new ItemStack());

        SyncVisualFromSlots();
        OnChange?.Invoke();
    }

    public void ExpandSlots(int add)
    {
        if (add <= 0)
            return;

        for (int i = 0; i < add; i++)
            Slots.Add(new ItemStack());

        OnChange?.Invoke();
    }

    public int CountOf(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return 0;

        int sum = 0;

        for (int i = 0; i < Slots.Count; i++)
        {
            if (Slots[i].itemId == itemId)
                sum += Slots[i].count;
        }

        return sum;
    }

    public bool Has(string itemId, int amount = 1)
    {
        return CountOf(itemId) >= amount;
    }

    public bool TryAdd(string itemId, int amount)
    {
        if (string.IsNullOrEmpty(itemId))
            return false;

        if (amount <= 0)
            return true;

        if( CanAdd( itemId, amount ) == false )
            return false;

        int before = CountOf(itemId);
        int left = amount;

        // 같은 itemId 슬롯에 먼저 채우기
        for (int i = 0; i < Slots.Count && left > 0; i++)
        {
            var s = Slots[i];

            if (s.IsEmpty || s.itemId != itemId)
                continue;

            int canPut = defaultMaxStack - s.count;
            if (canPut <= 0)
                continue;

            int put = Mathf.Min(canPut, left);
            s.count += put;
            left -= put;
            Slots[i] = s;
        }

        // 빈 슬롯에 새로 넣기
        for (int i = 0; i < Slots.Count && left > 0; i++)
        {
            var s = Slots[i];

            if (!s.IsEmpty)
                continue;

            s.itemId = itemId;

            int put = Mathf.Min(defaultMaxStack, left);
            s.count = put;
            left -= put;

            Slots[i] = s;
        }

        if (left > 0)
            return false;

        int after = CountOf(itemId);
        int added = after - before;

        if (useHeadStackVisual && added > 0)
            VisualAdd(itemId, added);

        OnChange?.Invoke();
        return true;
    }

    public bool CanAdd( string itemId, int amount )
    {
        if( string.IsNullOrEmpty( itemId ) )
            return false;

        if( amount <= 0 )
            return true;

        long space = 0;
        foreach( var slot in Slots )
        {
            if( slot.IsEmpty )
                space += Mathf.Max( 0, defaultMaxStack );
            else if( slot.itemId == itemId )
                space += Mathf.Max( 0, defaultMaxStack - slot.count );

            if( space >= amount )
                return true;
        }

        return false;
    }

    // 직원 초기화에서만 호출한다. 플레이어와 손님의 기존 설정은 유지한다.
    public bool SetCarryCapacity( int slotCount, int maxStack )
    {
        if( slotCount <= 0 || maxStack <= 0 )
            return false;

        foreach( var slot in Slots )
        {
            if( slot.IsEmpty == false )
                return false;
        }

        Slots.Clear();
        startSlot = slotCount;
        defaultMaxStack = maxStack;

        for( int i = 0; i < slotCount; i++ )
            Slots.Add( new ItemStack() );

        SyncVisualFromSlots();
        OnChange?.Invoke();
        return true;
    }

    internal void RestoreTownItems(List<ItemStack> items)
    {
        int index = 0;
        foreach (var item in items)
        {
            if (item.IsEmpty)
                continue;

            // A capacity change must not discard items from a saved inventory.
            if (index == Slots.Count)
                Slots.Add(item);
            else
                Slots[index] = item;
            index++;
        }

        SyncVisualFromSlots();
        OnChange?.Invoke();
    }

    public bool TryRemove(string itemId, int amount)
    {
        return TryRemoveAndApply( itemId, amount, null );
    }

    // 실패 시 부수 효과가 없는 처리를 알림 전에 실행한다. 실패하면 슬롯도 복원한다.
    public bool TryRemoveAndApply( string itemId, int amount, Func<bool> onRemoved )
    {
        if (string.IsNullOrEmpty(itemId))
            return false;

        if (amount <= 0)
            return true;

        int before = CountOf(itemId);
        if (before < amount)
            return false;

        var previousSlots = onRemoved != null ? new List<ItemStack>( Slots ) : null;
        int left = amount;

        for (int i = 0; i < Slots.Count && left > 0; i++)
        {
            var s = Slots[i];

            if (s.itemId != itemId)
                continue;

            int take = Mathf.Min(s.count, left);
            s.count -= take;
            left -= take;

            if (s.count <= 0)
                s.Clear();

            Slots[i] = s;
        }

        int after = CountOf(itemId);
        int removed = before - after;

        if( onRemoved != null && onRemoved() == false )
        {
            Slots.Clear();
            Slots.AddRange( previousSlots );
            return false;
        }

        if( onRemoved != null )
            SyncVisualFromSlots();
        else if( useHeadStackVisual && removed > 0 )
            VisualRemoveById(itemId, removed);

        OnChange?.Invoke();
        return true;
    }

    private void VisualAdd(string itemId, int amount)
    {
        if (!useHeadStackVisual)
            return;

        if (stackRoot == null)
        {
            Debug.LogWarning("[Inventory] stackRoot 미할당", this);
            return;
        }

        if (itemAssetManager == null)
        {
            Debug.LogWarning("[Inventory] itemAssetManager 미할당", this);
            return;
        }

        GameObject prefab = itemAssetManager.GetPrefab(itemId);
        if (prefab == null)
        {
            Debug.LogWarning($"[Inventory] prefab 없음. itemId={itemId}", this);
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            GameObject obj = Instantiate(prefab, stackRoot);
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;

            visualStack.Add(new VisualEntry
            {
                itemId = itemId,
                obj = obj
            });
        }

        RepositionVisual();
    }

    private int VisualRemoveById(string itemId, int amount)
    {
        int removed = 0;

        for (int i = visualStack.Count - 1; i >= 0 && removed < amount; i--)
        {
            var e = visualStack[i];

            if (e == null || e.obj == null)
            {
                visualStack.RemoveAt(i);
                continue;
            }

            if (e.itemId != itemId)
                continue;

            GameObject obj = e.obj;
            visualStack.RemoveAt(i);
            Destroy(obj);
            removed++;
        }

        if (removed > 0)
            RepositionVisual();

        return removed;
    }

    private void RepositionVisual()
    {
        for (int i = 0; i < visualStack.Count; i++)
        {
            var e = visualStack[i];

            if (e == null || e.obj == null)
                continue;

            e.obj.transform.localPosition = Vector3.up * (offsetY * i);
            e.obj.transform.localRotation = Quaternion.identity;
        }
    }

    public void SyncVisualFromSlots()
    {
        for (int i = visualStack.Count - 1; i >= 0; i--)
        {
            var e = visualStack[i];
            if (e != null && e.obj != null)
                Destroy(e.obj);
        }

        visualStack.Clear();

        if (!useHeadStackVisual)
            return;

        if (itemAssetManager == null)
            return;

        for (int i = 0; i < Slots.Count; i++)
        {
            var s = Slots[i];
            if (s.IsEmpty)
                continue;

            VisualAdd(s.itemId, s.count);
        }

        RepositionVisual();
    }

    // 인벤토리를 특정 아이템으로 초기화하고 채우는 메서드 (손님용)
    public void InitializeInventoryWithItem(string itemId, int amount)
    {
        // 1. 인벤토리 슬롯이 비어있는지 확인하고, 혹시 들어있는 아이템이 있다면 비워줌
        for (int i = 0; i < Slots.Count; i++)
        {
            Slots[i] = new ItemStack();
        }

        // 2. 머리 위에 표시되는 시각적 객체(Visual) 초기화
        SyncVisualFromSlots();

        // 3. 아이템 추가
        if (!TryAdd(itemId, amount))
        {
            Debug.LogWarning($"[Inventory] 아이템 초기화 중 추가 실패: {itemId}, {amount}");
        }
    }
}
