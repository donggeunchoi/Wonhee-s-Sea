using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerInteractStand : MonoBehaviour
{
    [SerializeField] private Inventory inventory;
    [SerializeField] private float range = 1.5f;

    [Header("자동 상호작용 옵션")]
    [SerializeField] private float interactCooldown ;
    [SerializeField] private int holdFrames;

    [Header("최초 접근 대기 시간")]
    [SerializeField]
    private float interactDelay = 1f;

    private float targetStayTime;
    private float lastInteractTime;

    private MonoBehaviour lastTarget;
    private int sameTargetFrameCount;
    private Container activeContainer;

    private void Start()
    {
        if( inventory == null )
            inventory = GetComponent<Inventory>();

        if( inventory == null || UserManager.Ins == null || UserManager.Ins.userInfo == null )
        {
            Debug.LogError( "플레이어 인벤토리 또는 유저 데이터가 없습니다.", this );
            return;
        }

        // 플레이어 운반량만 적용한다. 직원과 손님의 인벤토리 설정은 변경하지 않는다.
        if( inventory.SetCarryCapacity( inventory.Capacity, UserManager.Ins.userInfo.maxCarryCount ) == false )
        {
            Debug.LogError( "플레이어 운반량 초기화에 실패했습니다. 슬롯 수, 운반량 및 기존 소지품을 확인해주세요.", this );
            return;
        }

        UserManager.Ins.RestoreTownInventory(inventory);
    }

    void Update()
    {
        if (inventory == null)
            return;

        var target = FindNearestTargetStand();

        if (target == null)
        {
            if (activeContainer != null)
            {
                activeContainer.SetVisualActive(false);
                activeContainer = null;
            }

            lastTarget = null;
            sameTargetFrameCount = 0;
            targetStayTime = 0f;
            return;
        }

        if( activeContainer != null && target != activeContainer )
        {
            activeContainer.SetVisualActive( false );
            activeContainer = null;
        }

        if (target != lastTarget)
        {
            lastTarget = target;
            sameTargetFrameCount = 1;
            targetStayTime = 0f;

            // 접근 대기가 끝나면 첫 상호작용을 바로 실행할 수 있도록 한다.
            lastInteractTime = Time.time - interactCooldown;
            return;
        }

        sameTargetFrameCount++;
        targetStayTime += Time.deltaTime;

        if (sameTargetFrameCount < holdFrames)
            return;

        if (targetStayTime < interactDelay)
            return;

        if (Time.time - lastInteractTime < interactCooldown)
            return;

        InteractWithTarget(target);
        lastInteractTime = Time.time;
    }

    private void InteractWithTarget(MonoBehaviour target)
    {
        if (target == null)
            return;

        if (target is StorageStand storage)
        {
            storage.Interact(inventory);
            return;
        }

        if (target is CTStandContent ctStand)
        {
            ctStand.Interact(inventory);
            return;
        }

        if (target is CBStandContent cbStand)
        {
            cbStand.Interact(inventory);
            return;
        }

        if (target is Container container)
        {
            if (activeContainer != null && activeContainer != container)
                activeContainer.SetVisualActive(false);

            activeContainer = container;
            container.Interact();
            return;
        }
    }

    public bool IsInInteractionRange( Collider2D targetCollider )
    {
        if( targetCollider == null || targetCollider.enabled == false || targetCollider.gameObject.activeInHierarchy == false )
            return false;

        Vector2 position = transform.position;
        return ( targetCollider.ClosestPoint( position ) - position ).sqrMagnitude <= range * range;
    }

    private bool HasInput( StandManager.IEmployeeTarget target )
    {
        foreach( var slot in inventory.Slots )
        {
            if( slot.IsEmpty == false && target.GetInputSpace( slot.itemId ) > 0 )
                return true;
        }
        return false;
    }

    private MonoBehaviour FindNearestTargetStand()
    {
        if( UserManager.Ins == null )
            return null;

        Collider2D[] hits = Physics2D.OverlapCircleAll( transform.position, range );
        MonoBehaviour bestTarget = null;
        int bestPriority = int.MaxValue;
        float bestDistance = float.MaxValue;
        Vector2 position = transform.position;

        foreach( var hit in hits )
        {
            if( hit == null )
                continue;

            MonoBehaviour target = null;
            int priority = 2;
            var storage = hit.GetComponentInParent<StorageStand>();
            var ctStand = hit.GetComponentInParent<CTStandContent>();
            var cbStand = hit.GetComponentInParent<CBStandContent>();
            var container = hit.GetComponentInParent<Container>();

            if( storage != null && storage.isActiveAndEnabled && UserManager.Ins.IsStandUnlocked( storage.StandId ) && HasInput( storage ) )
            {
                target = storage;
                priority = 0;
            }
            else if( ctStand != null && ctStand.isActiveAndEnabled && UserManager.Ins.IsStandUnlocked( ctStand.StandId ) )
            {
                if( HasInput( ctStand ) )
                {
                    target = ctStand;
                    priority = 0;
                }
                else if( ctStand.CanPickupOutput( inventory ) )
                {
                    target = ctStand;
                    priority = 1;
                }
            }
            else if( cbStand != null && cbStand.isActiveAndEnabled && UserManager.Ins.IsStandUnlocked( cbStand.StandId ) )
            {
                if( HasInput( cbStand ) )
                {
                    target = cbStand;
                    priority = 0;
                }
                else if( cbStand.CanPickupOutput( inventory ) )
                {
                    target = cbStand;
                    priority = 1;
                }
            }
            else if( container != null && container.isActiveAndEnabled )
            {
                target = container;
            }

            if( target == null )
                continue;

            float distance = ( hit.ClosestPoint( position ) - position ).sqrMagnitude;
            if( priority < bestPriority || priority == bestPriority && distance < bestDistance )
            {
                bestTarget = target;
                bestPriority = priority;
                bestDistance = distance;
            }
        }

        return bestTarget;
    }
}
