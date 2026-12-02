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

    private void Awake()
    {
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
        txGold.text = string.Format("{0}", UserManager.Ins.userInfo.gold);
        txDia.text = string.Format("{0}", UserManager.Ins.userInfo.dia);
        txEnchant.text = string.Format("{0}", UserManager.Ins.userInfo.enchant);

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
    }
}
