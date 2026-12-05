using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UniRx;
using TMPro;

[Serializable]
public class PopupBoxStoreTap
{
    public EStoreType storeType;
    public GameObject btOn;
    public Button btOff;
}

public class PopupBoxShop : MonoBehaviour
{
    [Header("상단탭")]
    [SerializeField]
    List<PopupBoxStoreTap> storeTaps = new List<PopupBoxStoreTap>();

    [Header("장비, 재료 UI")]
    [SerializeField]
    GameObject storeScrollView;

    [Header("장비, 재료 아이템")]
    [SerializeField]
    ShopItemContent itemContent;
    [SerializeField]
    Transform itemTransform;

    [Header( "아이템 상세" )]
    [SerializeField]
    PopupBoxItemInfo itemInfoPrefab;

    [Header("재화 UI")]
    [SerializeField]
    TextMeshProUGUI txGold;
    [SerializeField]
    TextMeshProUGUI txDia;
    [SerializeField]
    TextMeshProUGUI txEnchant;

    EStoreType currentType = EStoreType.Equipment;

    List<StoreData> storeDatas = new List<StoreData>();
    List<ShopItemContent> shopItemContents = new List<ShopItemContent>();
    StoreData selectedStore;
    ItemDataTable selectedItem;
    Sprite selectedIcon;
    GridLayoutGroup itemGrid;
    ScrollRect scrollRect;

    private void Awake()
    {
        itemGrid = itemTransform.GetComponent<GridLayoutGroup>();
        scrollRect = storeScrollView.GetComponent<ScrollRect>();
        storeDatas = JsonManager.Ins.GetJson<StoreData>();
        foreach (var tap in storeTaps)
        {
            tap.btOff.onClick.AsObservable().Subscribe(_ =>
            {
                InitData(tap.storeType);
            }).AddTo(this);
        }

        UserManager.Ins.OnResources.AsObservable().Subscribe(_ =>
        {
            InitData(currentType);
        }).AddTo(this);

        UserManager.Ins.OnLanguageChanged.Subscribe( _ =>
        {
            InitData( currentType );
            if( selectedStore != null && selectedItem != null && itemInfoPrefab != null && itemInfoPrefab.gameObject.activeSelf )
                ShowItemInfo( selectedStore, selectedItem, selectedIcon );
        } ).AddTo( this );
    }

    private void OnEnable()
    {
        transform.SetAsLastSibling();
        InitData(currentType);
    }

    private void OnDisable()
    {
        selectedStore = null;
        selectedItem = null;
        selectedIcon = null;
        if(itemInfoPrefab != null )
            itemInfoPrefab.OnClickClose();
    }

    void ShowItemInfo( StoreData storeData, ItemDataTable itemTable, Sprite icon )
    {
        if( storeData == null || itemTable == null || itemInfoPrefab == null || UserManager.Ins == null )
            return;

        selectedStore = storeData;
        selectedItem = itemTable;
        selectedIcon = icon;
        var data = new ItemInfoPopupData
        {
            id = itemTable.itemId,
            icon = icon,
            name = UserManager.Ins.GetItemName( itemTable.itemId, itemTable.name ),
            hasOwnedCount = false
        };

        var userManager = UserManager.Ins;
        var equipInfo = userManager?.equipInfo;
        Action<bool> onEquip = null;
        Action<int, int> onUpgrade = null;

        if( ( EItemType ) itemTable.itemType1 == EItemType.Weapon && equipInfo != null &&
            equipInfo.TryGetWeaponLevel( itemTable.itemId, out int level ) )
        {
            data.isEquipped = equipInfo.EquipWeapon == itemTable.itemId;
            data.canEquip = true;
            onEquip = isEquip =>
            {
                if( isEquip == false || userManager.TryEquipWeapon( itemTable.itemId ) == false )
                    return;

                BackendManager.Ins.SaveData();
                ShowItemInfo( storeData, itemTable, icon );
            };

            int cost = storeData.sellCost;
            data.hasUpgrade = level < int.MaxValue;
            data.level = level;
            data.upgradeCost = cost >= 0 ? cost.ToString( "N0" ) : string.Empty;
            data.upgradeCostIcon = SpriteManager.Ins.OnGetSprite( EItemType.Enchant );
            data.canUpgrade = userManager.CanUpgradeWeapon( itemTable.itemId, cost );
            onUpgrade = ( itemID, count ) => OnUpgrade( storeData, itemTable, icon, itemID, count );
        }

        if( ( EItemType ) itemTable.itemType1 == EItemType.Skin && equipInfo != null && equipInfo.SkinEquipData != null && equipInfo.SkinEquipData.Contains( itemTable.itemId ) )
        {
            data.isEquipped = equipInfo.EquipSKin == itemTable.itemId;
            data.canEquip = true;
            data.canUnequip = true;
            onEquip = isEquip =>
            {
                if( userManager.TryEquipSkin( isEquip ? itemTable.itemId : 0 ) == false )
                    return;

                BackendManager.Ins.SaveData();
                ShowItemInfo( storeData, itemTable, icon );
            };
        }

        itemInfoPrefab.InitData( data, onEquip, onUpgrade );
        itemInfoPrefab.gameObject.SetActive( true );
    }

    void OnUpgrade( StoreData storeData, ItemDataTable itemTable, Sprite icon, int itemID, int count )
    {
        if( count != 1 || itemTable.itemId != itemID || storeData.targetId != itemID )
            return;

        var userManager = UserManager.Ins;
        var backendManager = BackendManager.Ins;
        if( userManager == null || backendManager == null )
            return;

        if( userManager.TryUpgradeWeapon( itemID, storeData.sellCost ) )
        {
            backendManager.SaveData();
            userManager.OnResources.OnNext( true );
        }

        ShowItemInfo( storeData, itemTable, icon );
    }

    void InitData(EStoreType type)
    {
        bool isCategoryChanged = currentType != type;
        txGold.text = UserManager.Ins.userInfo.gold.ToString( "N0" );
        txDia.text = UserManager.Ins.userInfo.dia.ToString( "N0" );
        txEnchant.text = UserManager.Ins.userInfo.enchant.ToString( "N0" );

        var storeJsons = storeDatas.FindAll(info => info.storeType == (int)type);

        currentType = type;
        foreach (var tap in storeTaps)
        {
            if (tap.storeType == type)
            {
                tap.btOn.SetActive(true);
            }
            else
            {
                tap.btOn.SetActive(false);
            }
        }

        storeScrollView.SetActive(true);

        for (int i = 0; i < storeJsons.Count; i++)
        {
            if (i >= shopItemContents.Count)
            {
                var shopItem = Instantiate(itemContent, itemTransform, false);
                shopItem.SetItemInfoAction( ShowItemInfo );
                shopItemContents.Add(shopItem);
            }

            var content = shopItemContents[i];
            content.InitData(storeJsons[i]);
            content.gameObject.SetActive(true);
        }

        for (int i = storeJsons.Count; i < shopItemContents.Count; i++)
        {
            shopItemContents[i].gameObject.SetActive(false);
        }

        ReflashGrid();
        if( isCategoryChanged && scrollRect != null )
        {
            scrollRect.StopMovement();
            scrollRect.content.anchoredPosition = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        ReflashGrid();
    }

    void ReflashGrid()
    {
        var contentRect = itemTransform as RectTransform;
        if( itemGrid == null || contentRect == null )
            return;

        float width = ( contentRect.rect.width - itemGrid.padding.horizontal - itemGrid.spacing.x ) / 2f;
        if( width <= 0f )
            return;

        Vector2 size = new Vector2( width, width * 1.12f );
        if( itemGrid.cellSize != size )
            itemGrid.cellSize = size;
    }

    public void OnClickClose()
    {
        gameObject.SetActive( false );
    }
}
