using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class StandManager : Singleton<StandManager>
{// 매대를 전체적으로 관리하기 위한 .cs
    //스텐드타입 
    //매대 인터페이스
    public interface IStand
    {
        int StandId { get; }
        Transform EmployeeWorkPoint { get; }
        EOperationStandType Type { get; }
        bool IsBusy { get; }
        float progress { get; }
        void Interact(StandContext context);
    }

    public interface IEmployeeSource : IStand
    {
        int GetAvailableCount( string itemId );
        bool TryReserveItem( Inventory inventory, string itemId );
        void CancelReservation( Inventory inventory );
        bool TryCompleteDelivery( Inventory inventory, string itemId, Func<bool> deposit );
    }

    public interface IEmployeeTarget : IStand
    {
        int GetInputSpace( string itemId );
        bool TryDepositInput( Inventory inventory, string itemId, int amount );
    }

    [SerializeField] private List<IStand> _stands = new List<IStand>();


    public void Register(IStand stand)
    {
        if (_stands == null)
            return;
        if (_stands.Contains(stand))
            return;
        _stands.Add(stand);
    }

    public void Unregister(IStand stand)
    {
        _stands.Remove(stand);
    }

    public IStand GetNearest(Vector3 pos, float range)
    {
        IStand best = null;
        float bestSqr = range * range;

        foreach (var s in _stands)
        {
            var mb = s as MonoBehaviour;
            if (mb == null) continue;

            float sqr = (mb.transform.position - pos).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = s;
            }
        }
        return best;
    }

    public StorageStand GetStandByItemId(string itemId)
    {
        Debug.Log($"[StandManager] 요청 아이템 ID: {itemId}");
        Debug.Log($"[StandManager] 등록된 매대 수: {_stands.Count}");

        foreach (var stand in _stands)
        {
            if (stand is StorageStand storageStand)
            {
                Debug.Log(
                    $"[StandManager] 매대 이름: {storageStand.name}, " +
                    $"판매 아이템 ID: {storageStand.SellItemId}"
                );

                if (storageStand.SellItemId == itemId)
                {
                    Debug.Log("[StandManager] 매대 탐색 성공");
                    return storageStand;
                }
            }
            else
            {
                Debug.Log($"[StandManager] 다른 매대 타입: {stand?.GetType().Name}");
            }
        }

        Debug.LogWarning(
            $"[StandManager] 해당 아이템을 파는 매대를 찾을 수 없습니다: {itemId}"
        );

        return null;
    }

    public StorageStand GetRandomStorageStand()
    {
        List<StorageStand> storageStands = new List<StorageStand>();

        foreach (var stand in _stands)
        {
            if (stand is StorageStand storageStand &&
                storageStand != null &&
                storageStand.isActiveAndEnabled &&
                !string.IsNullOrEmpty(storageStand.SellItemId))
            {
                storageStands.Add(storageStand);
            }
        }

        if (storageStands.Count == 0)
        {
            Debug.LogWarning("[StandManager] 선택 가능한 판매 매대가 없습니다.");
            return null;
        }

        int randomIndex = UnityEngine.Random.Range(0, storageStands.Count);

        return storageStands[randomIndex];
    }

    public class StandContext
    {
        public Inventory inventory;
    }

    public IStand GetStandByID(int standId)
    {
        if (standId <= 0)
            return null;

        foreach (var stand in _stands)
        {
            var component = stand as MonoBehaviour;
            if (component == null || component.isActiveAndEnabled == false)
                continue;

            if (stand.StandId == standId)
                return stand;
        }

        return null;
    }
}
