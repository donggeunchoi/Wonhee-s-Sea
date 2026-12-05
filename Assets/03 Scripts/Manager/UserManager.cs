using System.Collections;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UserManager : Singleton<UserManager>
{
    const string LANGUAGE_KEY = "Language";
    Dictionary<int, stringJson> dicStrings = new Dictionary<int, stringJson>();
    bool isStringDataLoaded;
    public ELanguage currentLanguage { get; private set; } = ELanguage.Korean;
    public Subject<Unit> OnLanguageChanged { get; } = new Subject<Unit>();

    public bool LoadStringData( List<stringJson> stringDatas = null )
    {
        if( stringDatas == null )
            stringDatas = JsonManager.Ins.GetJson<stringJson>();

        Dictionary<int, stringJson> loadedStrings = new Dictionary<int, stringJson>();
        foreach( var data in stringDatas )
        {
            if( data == null || data.stringID <= 0 || string.IsNullOrWhiteSpace( data.KR ) )
            {
                Debug.LogError( $"문자열 데이터가 올바르지 않습니다. StringID: {data?.stringID}" );
                return false;
            }

            if( loadedStrings.ContainsKey( data.stringID ) )
            {
                Debug.LogError( $"문자열 ID가 중복되었습니다. StringID: {data.stringID}" );
                return false;
            }

            loadedStrings.Add( data.stringID, data );
        }

        if( loadedStrings.Count == 0 )
            return false;

        dicStrings = loadedStrings;
        int language = PlayerPrefs.GetInt( LANGUAGE_KEY, ( int ) ELanguage.Korean );
        currentLanguage = language >= ( int ) ELanguage.Korean && language <= ( int ) ELanguage.Japanese ? ( ELanguage ) language : ELanguage.Korean;
        isLanguageInitialized = true;
        isStringDataLoaded = true;
        OnLanguageChanged.OnNext( Unit.Default );
        return true;
    }

    bool isLanguageInitialized;

    void InitLanguage()
    {
        if( isLanguageInitialized )
            return;

        int language = PlayerPrefs.GetInt( LANGUAGE_KEY, ( int ) ELanguage.Korean );
        currentLanguage = language >= ( int ) ELanguage.Korean && language <= ( int ) ELanguage.Japanese ? ( ELanguage ) language : ELanguage.Korean;
        isLanguageInitialized = true;
    }

    public void SetLanguage( ELanguage language )
    {
        if( language < ELanguage.Korean || language > ELanguage.Japanese )
            return;

        InitLanguage();
        if( currentLanguage == language )
            return;

        currentLanguage = language;
        PlayerPrefs.SetInt( LANGUAGE_KEY, ( int ) language );
        PlayerPrefs.Save();
        OnLanguageChanged.OnNext( Unit.Default );
    }

    public string GetString( int stringID, params object[] args )
    {
        InitLanguage();
        string value = null;
        if( dicStrings.TryGetValue( stringID, out stringJson data ) )
        {
            switch( currentLanguage )
            {
                case ELanguage.English: value = data.EN; break;
                case ELanguage.Chinese: value = data.CH; break;
                case ELanguage.Japanese: value = data.JP; break;
                default: value = data.KR; break;
            }
            if( string.IsNullOrWhiteSpace( value ) )
                value = data.KR;
        }
        else
        {
            value = StringID.GetDefault( stringID, currentLanguage );
        }

        if( value == null )
        {
            Debug.LogError( $"문자열 ID가 없습니다. StringID: {stringID}" );
            return $"[String:{stringID}]";
        }

        if( args == null || args.Length == 0 )
            return value;

        try
        {
            return string.Format( value, args );
        }
        catch( System.FormatException )
        {
            Debug.LogError( $"문자열 서식이 올바르지 않습니다. StringID: {stringID}" );
            string fallback = data != null ? data.KR : StringID.GetDefault( stringID );
            try
            {
                return string.Format( fallback ?? value, args );
            }
            catch( System.FormatException )
            {
                return fallback ?? value;
            }
        }
    }

    public string GetLocalizedText( string value )
    {
        int stringID = StringID.FindID( value );
        return stringID > 0 ? GetString( stringID ) : value;
    }

    public string GetItemName( int itemID, string fallback = null )
    {
        int stringID = StringID.ITEM_NAME_OFFSET + itemID;
        return dicStrings.ContainsKey( stringID ) || StringID.GetDefault( stringID ) != null ? GetString( stringID ) : fallback ?? itemID.ToString();
    }

    public string GetStandName( int standID, string fallback = null )
    {
        int stringID = StringID.STAND_NAME_OFFSET + standID;
        return dicStrings.ContainsKey( stringID ) || StringID.GetDefault( stringID ) != null ? GetString( stringID ) : fallback ?? standID.ToString();
    }

   public PuserInfo userInfo = new PuserInfo();
   public PDungeonInfo dungeonInfo = new PDungeonInfo();
    public PEquipInfo equipInfo = new PEquipInfo();
    internal PBuildingInfo buildingInfo = new PBuildingInfo();
    private readonly Dictionary<int, BuildingProduction> buildingProduction = new Dictionary<int, BuildingProduction>();
    private Inventory townInventory;
    private bool legacyUser;
    private bool legacyBuilding;
    private bool missingBuildingRow;
    private bool townCollectionsInitialized;
    public Subject<Unit> OnCollectionChanged { get; } = new Subject<Unit>();
    internal Subject<Unit> OnMainQuestChanged { get; } = new Subject<Unit>();
    List<QuestData> mainQuests = new List<QuestData>();
    bool isAdvancingMainQuest;
    bool isMainQuestCheckQueued;
    internal bool IsMainQuestReady { get; private set; }
    private bool applicationPaused;
    private bool skipProductionFrame;
    private float productionCheckpointTime;
    private const float ProductionCheckpointInterval = 10f;

    private void Start()
    {
        SceneManager.sceneLoaded += OnQuestSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnQuestSceneLoaded;
    }

    void OnQuestSceneLoaded( Scene scene, LoadSceneMode mode )
    {
        if( IsMainQuestReady == false || townCollectionsInitialized == false )
            return;

        if( scene.name == "Gwang_DungeonScene" )
            RecordCollection( ECollectionType.EnterScene, 1, ( int ) EQuestSceneType.Dungeon );
        else if( scene.name == "TownScene_Stage1" )
            RecordCollection( ECollectionType.EnterScene, 1, ( int ) EQuestSceneType.Town );
        else
            return;

        // 다음 포획 목표가 던전 스폰 초기화 전에 선택되어야 한다.
        AdvanceMainQuest( true );
    }

    internal void LoadBuildingInfo(PBuildingInfo data)
    {
        legacyBuilding = data != null && data.UnlockedStands == null;
        missingBuildingRow = data == null;
        buildingInfo = data ?? new PBuildingInfo();
        buildingInfo.Normalize();
        buildingProduction.Clear();
        townCollectionsInitialized = false;
        townInventory = null;
        productionCheckpointTime = 0f;
    }

    internal void LoadCollectionInfo(PuserInfo data, bool existingAccount)
    {
        userInfo = data ?? new PuserInfo();
        legacyUser = existingAccount && userInfo.CollectionCounts == null;
        userInfo.CollectionCounts ??= new Dictionary<string, double>();
    }

    private static string CollectionKey(ECollectionType type, int type2, int type3)
        => $"C{(int)type}_{type2}_{type3}";

    public double GetCollectedCount(ECollectionType type, int type2 = 0, int type3 = 0)
    {
        string key = CollectionKey(type, type2, type3);
        return userInfo.CollectionCounts != null && userInfo.CollectionCounts.TryGetValue(key, out double count)
            ? count : 0;
    }

    private void RecordCollection(ECollectionType type, double count, int type2 = 0, int type3 = 0)
    {
        if (count <= 0)
            return;

        userInfo.CollectionCounts ??= new Dictionary<string, double>();
        userInfo.CollectionCounts[CollectionKey(type, type2, type3)] =
            GetCollectedCount(type, type2, type3) + count;
        OnCollectionChanged.OnNext(Unit.Default);
        QueueMainQuestCheck();
    }

    internal void RecordIngredient(int itemId, int count)
    {
        var item = JsonManager.Ins.GetDataByKey<ItemDataTable>(itemId, entry => entry.itemId);
        if (item != null && item.itemType1 == (int)EItemType.Ingredient)
            RecordCollection(ECollectionType.Ingredient, count, item.itemType2, itemId);
    }

    internal void RecordProducedIngredient(int itemId, int count)
    {
        var item = JsonManager.Ins.GetDataByKey<ItemDataTable>(itemId, entry => entry.itemId);
        if (count <= 0 || item == null || item.itemType1 != (int)EItemType.Ingredient)
            return;

        RecordCollection(ECollectionType.Ingredient, count, item.itemType2, itemId);
        if (item.itemType2 != (int)EIngredientType.Sushi)
            return;

        RecordCollection(ECollectionType.SushiProduced, count, itemId);
        RecordCollection(ECollectionType.SushiProduced, count);
    }

    public bool LoadMainQuestData( List<QuestData> questDatas )
    {
        if( questDatas == null || questDatas.Count == 0 )
        {
            Debug.LogError( "QuestData 차트가 비어 있습니다." );
            return false;
        }

        List<QuestData> quests = new List<QuestData>();
        HashSet<int> questIDs = new HashSet<int>();
        foreach( var quest in questDatas )
        {
            if( quest == null || quest.QuestID <= 0 || questIDs.Add( quest.QuestID ) == false || quest.Value <= 0 || ( quest.InVaccum != 0 && quest.InVaccum != 1 ) || TryGetMainQuestCollection( quest, out _, out _, out _ ) == false || IsValidMainQuestReward( quest ) == false )
            {
                Debug.LogError( $"QuestData 차트가 올바르지 않습니다. QuestID: {quest?.QuestID}" );
                return false;
            }

            quests.Add( quest );
        }

        quests.Sort( ( first, second ) => first.QuestID.CompareTo( second.QuestID ) );
        mainQuests = quests;
        IsMainQuestReady = true;
        if( townCollectionsInitialized )
        {
            InitMainQuestProgress();
            AdvanceMainQuest( true );
        }
        return true;
    }

    internal QuestData ActiveMainQuest => IsMainQuestReady ? mainQuests.Find( quest => quest.QuestID == userInfo.MainQuestID ) : null;

    internal double GetMainQuestProgress( QuestData quest )
    {
        if( quest == null )
            return 0;

        return System.Math.Max( 0, GetMainQuestCount( quest ) - ( quest.InVaccum == 0 ? userInfo.MainQuestBaseline : 0 ) );
    }

    bool TryGetMainQuestCollection( QuestData quest, out ECollectionType type, out int type2, out int type3 )
    {
        type = ( ECollectionType ) quest.CollectionType1;
        type2 = quest.CollectionType2;
        type3 = 0;
        if( quest.CollectionType3 > 0 && type != ECollectionType.Ingredient )
            return false;

        switch( type )
        {
            case ECollectionType.EnterScene:
                return type2 == ( int ) EQuestSceneType.Town || type2 == ( int ) EQuestSceneType.Dungeon;
            case ECollectionType.UnlockStand:
                return type2 == 0 || JsonManager.Ins.GetDataByKey<StandData>( type2, data => data.standId ) != null;
            case ECollectionType.Gold:
            case ECollectionType.Dia:
            case ECollectionType.Rating:
                type2 = 0;
                return quest.CollectionType2 == 0 || quest.CollectionType2 == -1;
            case ECollectionType.Fish:
            case ECollectionType.DungeonFishCaught:
            {
                var item = JsonManager.Ins.GetDataByKey<ItemDataTable>( type2, data => data.itemId );
                return item != null && item.itemType1 == ( int ) EItemType.Fish;
            }
            case ECollectionType.SushiProduced:
                if( type2 == 0 )
                    return true;
                break;
            case ECollectionType.Ingredient:
                if( quest.CollectionType3 > 0 )
                {
                    var item = JsonManager.Ins.GetDataByKey<ItemDataTable>( quest.CollectionType3, data => data.itemId );
                    type3 = quest.CollectionType3;
                    return item != null && item.itemType1 == ( int ) EItemType.Ingredient && item.itemType2 == type2;
                }
                break;
            default:
                return false;
        }

        var ingredient = JsonManager.Ins.GetDataByKey<ItemDataTable>( type2, data => data.itemId );
        if( ingredient == null || ingredient.itemType1 != ( int ) EItemType.Ingredient )
            return false;

        if( type == ECollectionType.SushiProduced )
            return ingredient.itemType2 == ( int ) EIngredientType.Sushi;

        type3 = type2;
        type2 = ingredient.itemType2;
        return true;
    }

    double GetMainQuestCount( QuestData quest )
    {
        if( TryGetMainQuestCollection( quest, out ECollectionType type, out int type2, out int type3 ) == false )
            return 0;

        double count = GetCollectedCount( type, type2, type3 );
        if( type == ECollectionType.UnlockStand )
        {
            int unlockedCount = type2 == 0 ? buildingInfo.UnlockedStands?.Count ?? 0 : IsStandUnlocked( type2 ) ? 1 : 0;
            count = System.Math.Max( count, unlockedCount );
        }
        return count;
    }

    void SetMainQuestBaseline()
    {
        var quest = ActiveMainQuest;
        userInfo.MainQuestBaseline = quest != null && quest.InVaccum == 0 ? GetMainQuestCount( quest ) : 0;
    }

    void InitMainQuestProgress()
    {
        if( userInfo.MainQuestID == 0 && userInfo.LastCompletedQuestID == 0 )
        {
            // 기존 순서 기반 저장은 최초 한 번만 차트의 QuestID로 이전한다.
            int index = Mathf.Clamp( userInfo.MainQuestStep - 1, 0, mainQuests.Count );
            userInfo.LastCompletedQuestID = index > 0 ? mainQuests[ index - 1 ].QuestID : 0;
            userInfo.MainQuestID = index < mainQuests.Count ? mainQuests[ index ].QuestID : 0;
            userInfo.MainQuestStep = index + 1;
            SetMainQuestBaseline();
            return;
        }

        int activeIndex = mainQuests.FindIndex( quest => quest.QuestID == userInfo.MainQuestID && quest.QuestID > userInfo.LastCompletedQuestID );
        if( activeIndex >= 0 )
        {
            userInfo.MainQuestStep = activeIndex + 1;
            return;
        }

        // 삭제된 목표에는 보상을 지급하지 않고 다음 ID에서 진행한다.
        userInfo.LastCompletedQuestID = System.Math.Max( userInfo.LastCompletedQuestID, userInfo.MainQuestID );
        int nextIndex = mainQuests.FindIndex( quest => quest.QuestID > userInfo.LastCompletedQuestID );
        userInfo.MainQuestID = nextIndex >= 0 ? mainQuests[ nextIndex ].QuestID : 0;
        userInfo.MainQuestStep = nextIndex >= 0 ? nextIndex + 1 : mainQuests.Count + 1;
        SetMainQuestBaseline();
    }

    void QueueMainQuestCheck()
    {
        if( townCollectionsInitialized == false || IsMainQuestReady == false || isAdvancingMainQuest || isMainQuestCheckQueued )
            return;

        // 포획과 생산에서 여러 집계 키가 함께 갱신된 뒤 한 번 판정한다.
        isMainQuestCheckQueued = true;
        Observable.NextFrame().Subscribe( _ =>
        {
            isMainQuestCheckQueued = false;
            AdvanceMainQuest( true );
        } ).AddTo( this );
    }

    bool IsValidMainQuestReward( QuestData quest )
    {
        if( quest.RewardCount <= 0 )
            return false;

        EItemType type = ( EItemType ) quest.RewardType1;
        if( type == EItemType.Gold || type == EItemType.Dia || type == EItemType.Enchant )
            return quest.RewardType2 == -1 || quest.RewardType2 == 0;

        if( type != EItemType.Fish && type != EItemType.Ingredient && type != EItemType.Weapon && type != EItemType.Employee && type != EItemType.Skin )
            return false;

        var item = JsonManager.Ins.GetDataByKey<ItemDataTable>( quest.RewardType2, data => data.itemId );
        if( item == null || item.itemType1 != quest.RewardType1 )
            return false;

        return ( type != EItemType.Weapon && type != EItemType.Skin ) || quest.RewardCount == 1;
    }

    bool TryGiveMainQuestReward( QuestData quest )
    {
        switch( ( EItemType ) quest.RewardType1 )
        {
            case EItemType.Gold:
                if( userInfo.gold > int.MaxValue - quest.RewardCount )
                    return false;
                AddGold( quest.RewardCount );
                return true;
            case EItemType.Dia:
                if( userInfo.dia > int.MaxValue - quest.RewardCount )
                    return false;
                AddDia( quest.RewardCount );
                return true;
            case EItemType.Enchant:
                if( userInfo.enchant > int.MaxValue - quest.RewardCount )
                    return false;
                userInfo.enchant += quest.RewardCount;
                return true;
            case EItemType.Weapon:
            case EItemType.Skin:
            {
                if( equipInfo == null || JsonManager.Ins == null || IsValidMainQuestReward( quest ) == false )
                    return false;

                EItemType itemType = ( EItemType ) quest.RewardType1;
                bool isOwned = itemType == EItemType.Weapon ? equipInfo.TryGetWeaponLevel( quest.RewardType2, out _ ) : equipInfo.SkinEquipData != null && equipInfo.SkinEquipData.Contains( quest.RewardType2 );
                if( isOwned )
                    return TryGiveDuplicateMainQuestReward( quest );

                return AddItem( itemType, quest.RewardType2, quest.RewardCount );
            }
            default:
                return AddItem( ( EItemType ) quest.RewardType1, quest.RewardType2, quest.RewardCount );
        }
    }

    bool TryGiveDuplicateMainQuestReward( QuestData quest )
    {
        EStoreType storeType = ( EItemType ) quest.RewardType1 == EItemType.Weapon ? EStoreType.Equipment : EStoreType.Skin;
        var stores = JsonManager.Ins.GetJson<StoreData>();
        int gold = -1;
        if( stores != null )
        {
            foreach( var store in stores )
            {
                if( store == null || store.targetId != quest.RewardType2 || store.storeType != ( int ) storeType )
                    continue;

                if( store.sellCost < 0 || ( gold >= 0 && gold != store.sellCost ) )
                {
                    Debug.LogError( $"중복 퀘스트 보상의 상점 가격이 올바르지 않습니다. QuestID:{quest.QuestID}, ItemID:{quest.RewardType2}, StoreID:{store.storeId}" );
                    return false;
                }
                gold = store.sellCost;
            }
        }

        if( gold < 0 )
        {
            Debug.LogError( $"중복 퀘스트 보상의 상점 가격이 없습니다. QuestID:{quest.QuestID}, ItemID:{quest.RewardType2}" );
            return false;
        }

        return gold == 0 || TryAddGold( gold );
    }

    internal void AdvanceMainQuest( bool saveData = false )
    {
        if( IsMainQuestReady == false || townCollectionsInitialized == false || isAdvancingMainQuest )
            return;

        bool rewarded = false;
        bool employeeRewarded = false;
        isAdvancingMainQuest = true;
        try
        {
            var quest = ActiveMainQuest;
            while( quest != null && GetMainQuestProgress( quest ) >= quest.Value )
            {
                if( TryGiveMainQuestReward( quest ) == false )
                    break;

                employeeRewarded |= quest.RewardType1 == ( int ) EItemType.Employee;
                userInfo.LastCompletedQuestID = quest.QuestID;
                int index = mainQuests.FindIndex( data => data.QuestID > quest.QuestID );
                userInfo.MainQuestID = index >= 0 ? mainQuests[ index ].QuestID : 0;
                userInfo.MainQuestStep = index >= 0 ? index + 1 : mainQuests.Count + 1;
                // 다음 비누적 목표에는 직전 퀘스트의 보상을 포함하지 않는다.
                SetMainQuestBaseline();
                rewarded = true;
                quest = ActiveMainQuest;
            }
        }
        finally
        {
            isAdvancingMainQuest = false;
        }

        if( rewarded )
            OnResources.OnNext( true );
        if( employeeRewarded )
            OnRefreshEmployee.OnNext( true );
        OnMainQuestChanged.OnNext( Unit.Default );
        if( rewarded && saveData )
            BackendManager.Ins?.SaveData();
    }

    internal string GetMainQuestLabel( QuestData quest )
    {
        ECollectionType type = ( ECollectionType ) quest.CollectionType1;
        switch( type )
        {
            case ECollectionType.EnterScene:
                return GetString( quest.CollectionType2 == ( int ) EQuestSceneType.Dungeon ? StringID.ENTER_DUNGEON : StringID.ENTER_TOWN );
            case ECollectionType.UnlockStand:
            {
                var stand = JsonManager.Ins.GetDataByKey<StandData>( quest.CollectionType2, data => data.standId );
                return quest.CollectionType2 == 0 ? GetString( StringID.UNLOCK_STAND ) : GetString( StringID.UNLOCK_NAME, GetStandName( quest.CollectionType2, stand != null ? stand.name : quest.CollectionType2.ToString() ) );
            }
            case ECollectionType.Gold:
                return GetString( StringID.GOLD_GET );
            case ECollectionType.Dia:
                return GetString( StringID.DIA_GET );
            case ECollectionType.Rating:
                return GetString( StringID.RATING_GET );
            case ECollectionType.SushiProduced:
                if( quest.CollectionType2 == 0 )
                    return GetString( StringID.ALL_SUSHI );
                break;
        }

        int itemID = type == ECollectionType.Ingredient && quest.CollectionType3 > 0 ? quest.CollectionType3 : quest.CollectionType2;
        var item = JsonManager.Ins.GetDataByKey<ItemDataTable>( itemID, data => data.itemId );
        string name = GetItemName( itemID, item != null ? item.name : itemID.ToString() );
        if( type == ECollectionType.DungeonFishCaught )
            return GetString( StringID.CATCH_RETURN, name );
        if( type == ECollectionType.SushiProduced )
            return GetString( StringID.PRODUCE, name );
        return GetString( StringID.ACQUIRE, name );
    }

    internal void InitializeTownCollections()
    {
        if (townCollectionsInitialized)
            return;

        if( IsMainQuestReady == false && LoadMainQuestData( JsonManager.Ins.GetJson<QuestData>() ) == false )
            return;

        townCollectionsInitialized = true;
        if (legacyBuilding || (legacyUser && missingBuildingRow))
            buildingInfo.LegacyUnlockedThroughStage = Mathf.Max(1, userInfo.currentStage);

        legacyBuilding = false;
        missingBuildingRow = false;
        SeedCollection(userInfo.fishContainer, ECollectionType.Fish);
        SeedCollection(userInfo.ingredientContainer, ECollectionType.Ingredient);
        InitMainQuestProgress();
        AdvanceMainQuest();
        StartCoroutine(SaveTownCollectionMigration());
    }

    private IEnumerator SaveTownCollectionMigration()
    {
        yield return null;
        BackendManager.Ins?.SaveData();
    }

    private void SeedCollection(Dictionary<string, int> inventory, ECollectionType type)
    {
        if (inventory == null)
            return;

        userInfo.CollectionCounts ??= new Dictionary<string, double>();
        foreach (var entry in inventory)
        {
            if (entry.Value <= 0 || entry.Key.Length < 2 || entry.Key[0] != 'D' ||
                !int.TryParse(entry.Key.Substring(1), out int itemId))
                continue;

            string key = CollectionKey(type, itemId, 0);
            if (type == ECollectionType.Ingredient)
            {
                var item = JsonManager.Ins.GetDataByKey<ItemDataTable>(itemId, data => data.itemId);
                if (item == null || item.itemType1 != (int)EItemType.Ingredient)
                    continue;
                key = CollectionKey(type, item.itemType2, itemId);
            }
            if (!userInfo.CollectionCounts.ContainsKey(key))
                userInfo.CollectionCounts.Add(key, entry.Value);
        }
    }

    public bool AddDungeonFish(int fishId, int count)
    {
        if (!AddItem(EItemType.Fish, fishId, count))
            return false;

        RecordCollection(ECollectionType.DungeonFishCaught, count, fishId);
        if (!userInfo.HasDungeonFish)
        {
            userInfo.HasDungeonFish = true;
            OnCollectionChanged.OnNext(Unit.Default);
        }
        return true;
    }

    public void AddGold(int amount)
    {
        TryAddGold( amount );
    }

    public bool TryAddGold( int amount )
    {
        if( userInfo == null || amount <= 0 || userInfo.gold > int.MaxValue - amount )
            return false;

        userInfo.AddGold(amount);
        RecordCollection(ECollectionType.Gold, amount);
        return true;
    }

    public void AddDia(int amount)
    {
        if (amount <= 0 || userInfo.dia > int.MaxValue - amount)
            return;

        userInfo.dia += amount;
        RecordCollection(ECollectionType.Dia, amount);
    }

    public void AddExp(int amount)
    {
        if (amount <= 0 || userInfo.exp > int.MaxValue - amount)
            return;

        userInfo.AddExp(amount);
        RecordCollection(ECollectionType.Rating, amount);
    }

    public bool IsStandUnlocked(int standId)
        => buildingInfo.UnlockedStands?.ContainsKey(PBuildingInfo.GetKey(standId)) == true;

    internal void RestoreLegacyStand(StandData stand)
    {
        if (stand != null && buildingInfo.LegacyUnlockedThroughStage > 0 &&
            Mathf.Max(1, stand.stage) <= buildingInfo.LegacyUnlockedThroughStage && !IsStandUnlocked(stand.standId))
            buildingInfo.UnlockedStands[PBuildingInfo.GetKey(stand.standId)] = 1;
    }

    internal bool MeetsStandRequirements(List<StandRecipeInputData> inputs, bool useSecondInput)
    {
        bool hasInput = false;
        foreach (var input in inputs)
        {
            if (input == null || input.inputCount <= 0)
                continue;

            if (input.inputItemId1 > 0)
            {
                hasInput = true;
                if (!HasCollectedItem(input.inputItemId1))
                    return false;
            }
            if (useSecondInput && input.inputItemId2 > 0)
            {
                hasInput = true;
                if (!HasCollectedItem(input.inputItemId2))
                    return false;
            }
        }
        return hasInput;
    }

    private bool HasCollectedItem(int itemId)
    {
        var item = JsonManager.Ins.GetDataByKey<ItemDataTable>(itemId, data => data.itemId);
        if (item == null)
            return false;

        switch ((EItemType)item.itemType1)
        {
            case EItemType.Fish:
                return GetCollectedCount(ECollectionType.Fish, itemId) >= 1d;
            case EItemType.Ingredient:
                return GetCollectedCount(ECollectionType.Ingredient, item.itemType2, itemId) >= 1d;
            default:
                return false;
        }
    }

    internal bool TryUnlockStand(StandData stand, List<StandRecipeInputData> inputs, bool useSecondInput)
    {
        var backend = BackendManager.Ins;
        if( backend == null || stand == null || stand.standId <= 0 || stand.cost < 0 || IsStandUnlocked( stand.standId ) || userInfo == null || userInfo.gold < stand.cost )
            return false;

        buildingInfo.UnlockedStands ??= new Dictionary<string, int>();
        buildingInfo.UnlockedStands[PBuildingInfo.GetKey(stand.standId)] = 1;
        // 이벤트에서 같은 매대를 다시 구매하지 못하도록 상태와 비용을 먼저 반영한다.
        userInfo.gold -= stand.cost;
        RecordCollection( ECollectionType.UnlockStand, 1, stand.standId );
        RecordCollection( ECollectionType.UnlockStand, 1 );
        AdvanceMainQuest();
        backend.SaveData();
        OnResources.OnNext(true);
        return true;
    }

    internal BuildingProduction GetBuildingProduction(int standId, StandRecipeData recipe,
        List<StandRecipeInputData> inputs, bool useSecondInput, int capacity, bool autoContinue)
    {
        if (!buildingProduction.TryGetValue(standId, out var production))
        {
            production = new BuildingProduction(buildingInfo, standId, recipe, inputs, useSecondInput, capacity, autoContinue);
            buildingProduction.Add(standId, production);
        }
        return production;
    }

    internal void RestoreTownInventory(Inventory inventory)
    {
        inventory.RestoreTownItems(buildingInfo.PlayerItems);
        townInventory = inventory;
    }

    internal void CaptureBuildingInfo()
    {
        foreach (var entry in buildingProduction)
            entry.Value.Capture(buildingInfo, entry.Key);

        if (townInventory != null)
            buildingInfo.PlayerItems = townInventory.Slots.FindAll(item => !item.IsEmpty);
    }

    private void Update()
    {
        if (applicationPaused)
            return;
        if (skipProductionFrame)
        {
            skipProductionFrame = false;
            return;
        }

        bool completed = false;
        bool processing = false;
        foreach (var production in buildingProduction.Values)
        {
            completed |= production.Advance(Time.unscaledDeltaTime);
            processing |= production.IsProcessing;
        }

        if (processing)
            productionCheckpointTime += Time.unscaledDeltaTime;

        if (completed || productionCheckpointTime >= ProductionCheckpointInterval)
        {
            productionCheckpointTime = 0f;
            BackendManager.Ins?.SaveData();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        skipProductionFrame = !paused;
        if (paused && buildingProduction.Count > 0)
            BackendManager.Ins?.SaveData();
    }
   

    public Subject<int> OnFishID = new Subject<int>();
    public List<int> dungeonSpawnFishIds = new List<int>();

    public Subject<bool> OnResources = new Subject<bool>(); //구매 및 재화 사용시 새로고침 용도
    public Subject<bool> OnRefreshEmployee = new Subject<bool>(); // 직원 구매시 생성을 위한 새로고침 용도

    //유저 닉네임
    public string userNickName = "";

    // 유저 indate
    public string userIndate = "";

    // 유저 게이머 아이디
    public string userGamerID = "";

    public bool CanHireEmployee( int itemID, int count = 1 )
    {
        if( equipInfo == null || count <= 0 )
            return false;

        var items = JsonManager.Ins?.GetJson<ItemDataTable>();
        var employee = items?.Find( item => item != null && item.itemId == itemID &&
            item.itemType1 == ( int ) EItemType.Employee );
        return employee != null && employee.itemType2 != ( int ) EmployeeType.None && System.Enum.IsDefined( typeof( EmployeeType ), employee.itemType2 );
    }

    public bool AddItem( EItemType itemType, int itemID, int count )
    {
        if( itemID <= 0 || count <= 0 )
            return false;

        string key = "D" + itemID;

        switch( itemType )
        {
            case EItemType.Fish:
            {
                if( userInfo == null )
                    return false;

                if( userInfo.fishContainer == null )
                    userInfo.fishContainer = new Dictionary<string, int>();

                userInfo.fishContainer.TryGetValue( key, out int currentCount );
                if( currentCount < 0 || currentCount > int.MaxValue - count )
                    return false;

                userInfo.AddFish( itemID.ToString(), count );
                RecordCollection(ECollectionType.Fish, count, itemID);
                return true;
            }
            case EItemType.Ingredient:
            {
                if( userInfo == null )
                    return false;

                if( userInfo.ingredientContainer == null )
                    userInfo.ingredientContainer = new Dictionary<string, int>();

                userInfo.ingredientContainer.TryGetValue( key, out int currentCount );
                if( currentCount < 0 || currentCount > int.MaxValue - count )
                    return false;

                userInfo.ingredientContainer[ key ] = currentCount + count;
                RecordIngredient(itemID, count);
                return true;
            }
            case EItemType.Weapon:
            {
                // 장비는 수량 대신 보유 여부와 레벨을 관리한다.
                if( equipInfo == null || count != 1 )
                    return false;

                if( equipInfo.WeaponLevelData == null )
                    equipInfo.WeaponLevelData = new Dictionary<string, int>();

                if( equipInfo.WeaponLevelData.TryGetValue( key, out int level ) && level >= 0 )
                    return false;

                equipInfo.WeaponLevelData[ key ] = 0;
                return true;
            }
            case EItemType.Employee:
            {
                if( !CanHireEmployee( itemID, count ) )
                    return false;

                if( equipInfo.EmployeeLevelData == null )
                    equipInfo.EmployeeLevelData = new Dictionary<string, int>();

                if( equipInfo.haveEmploies == null )
                    equipInfo.haveEmploies = new Dictionary<string, int>();

                equipInfo.haveEmploies.TryGetValue( key, out int currentCount );
                if( currentCount < 0 || currentCount > int.MaxValue - count )
                    return false;

                if( equipInfo.EmployeeLevelData.TryGetValue( key, out int level ) == false || level < 0 )
                    equipInfo.EmployeeLevelData[ key ] = 0;

                equipInfo.AddEmployee(itemID, count);
                return true;
            }
            case EItemType.Skin:
            {
                // 스킨은 중복 수량 없이 보유 ID만 등록한다.
                if( equipInfo == null || count != 1 )
                    return false;

                if( equipInfo.SkinEquipData == null )
                    equipInfo.SkinEquipData = new List<int>();

                if( equipInfo.SkinEquipData.Contains( itemID ) )
                    return false;

                equipInfo.SkinEquipData.Add( itemID );
                return true;
            }
        }

        return false;
    }

    bool isPurchasingStoreItem;

    public bool TryPurchaseStoreItem( int storeID )
    {
        if( isPurchasingStoreItem || userInfo == null )
            return false;

        var stores = JsonManager.Ins.GetJson<StoreData>();
        var items = JsonManager.Ins.GetJson<ItemDataTable>();
        var store = stores?.Find( info => info != null && info.storeId == storeID );
        var item = store != null ? items?.Find( info => info != null && info.itemId == store.targetId ) : null;
        if( store == null || item == null || store.sellCost < 0 || userInfo.gold < store.sellCost )
            return false;

        if( store.storeType == ( int ) EStoreType.Ingredient && userInfo.HasDungeonFish == false )
            return false;

        isPurchasingStoreItem = true;
        try
        {
            // 컬렉션 알림 전에 비용을 예약해 재진입과 지급만 남는 구매를 막는다.
            userInfo.gold -= store.sellCost;
            if( AddItem( ( EItemType ) item.itemType1, item.itemId, 1 ) == false )
            {
                userInfo.gold += store.sellCost;
                return false;
            }

            if( store.sellCost > 0 && ActiveMainQuest != null )
                AdvanceMainQuest();

            return true;
        }
        finally
        {
            isPurchasingStoreItem = false;
        }
    }

    public bool TryEquipWeapon( int itemID )
    {
        if( equipInfo == null || equipInfo.EquipWeapon == itemID || equipInfo.TryGetWeaponLevel( itemID, out _ ) == false )
            return false;

        equipInfo.EquipWeapon = itemID;
        return true;
    }

    public Subject<Unit> OnSkinEquipChanged { get; } = new Subject<Unit>();

    public bool TryEquipSkin( int itemID )
    {
        if( equipInfo == null || equipInfo.EquipSKin == itemID )
            return false;

        if( itemID != 0 && ( equipInfo.SkinEquipData == null || equipInfo.SkinEquipData.Contains( itemID ) == false ) )
            return false;

        if( itemID != 0 && itemID != 80001 && Resources.Load<RuntimeAnimatorController>( string.Format( "SkinAnimations/SK_{0}_Town", itemID ) ) == null )
            return false;

        equipInfo.EquipSKin = itemID;
        OnSkinEquipChanged.OnNext( Unit.Default );
        return true;
    }

    public bool CanUpgradeWeapon( int itemID, int cost )
    {
        return cost >= 0 && userInfo != null && userInfo.enchant >= cost && equipInfo != null && equipInfo.TryGetWeaponLevel( itemID, out int level ) && level < int.MaxValue;
    }

    public bool TryUpgradeWeapon( int itemID, int cost )
    {
        if( CanUpgradeWeapon( itemID, cost ) == false )
            return false;

        if( ConsumeGood( EGoodType.Enchant, cost ) == false )
            return false;

        equipInfo.WeaponLevelUp( itemID, 1 );
        return true;
    }

    public bool ConsumeGood( EGoodType goodType, int cost )
    {
        if( userInfo == null || cost < 0 )
            return false;

        switch( goodType )
        {
            case EGoodType.Gold:
            {
                if( userInfo.gold < cost )
                    return false;

                userInfo.gold -= cost;
                if (cost > 0 && ActiveMainQuest != null)
                    AdvanceMainQuest();
                return true;
            }
            case EGoodType.Dia:
            {
                if( userInfo.dia < cost )
                    return false;

                userInfo.dia -= cost;
                if( cost > 0 && ActiveMainQuest != null )
                    AdvanceMainQuest();
                return true;
            }
            case EGoodType.Enchant:
            {
                if( userInfo.enchant < cost )
                    return false;

                userInfo.enchant -= cost;
                if( cost > 0 && ActiveMainQuest != null )
                    AdvanceMainQuest();
                return true;
            }
        }

        return false;
    }

    public void SetDungeonSpawnFishIdsFromPlacedStands()
    {
        BackendManager.Ins?.SaveData();
        dungeonSpawnFishIds.Clear();

        HashSet<int> placedStandIds = GetPlacedContentStandIds();
        if (placedStandIds.Count == 0)
            return;

        List<StandRecipeData> recipeDatas = JsonManager.Ins.GetJson<StandRecipeData>();
        List<StandRecipeInputData> inputDatas = JsonManager.Ins.GetJson<StandRecipeInputData>();

        if (recipeDatas == null || inputDatas == null)
            return;

        HashSet<int> fishIds = new HashSet<int>();

        for (int i = 0; i < recipeDatas.Count; i++)
        {
            StandRecipeData recipe = recipeDatas[i];
            if (recipe == null || !placedStandIds.Contains(recipe.standId))
                continue;

            for (int j = 0; j < inputDatas.Count; j++)
            {
                StandRecipeInputData input = inputDatas[j];
                if (input == null || input.recipeId != recipe.recipeId)
                    continue;

                AddFishInputId(input.inputItemId1, fishIds);
                AddFishInputId(input.inputItemId2, fishIds);
            }
        }

        dungeonSpawnFishIds.AddRange(fishIds);
    }

    private HashSet<int> GetPlacedContentStandIds()
    {
        HashSet<int> standIds = new HashSet<int>();

        CTStandContent[] ctStands = FindObjectsOfType<CTStandContent>();
        for (int i = 0; i < ctStands.Length; i++)
        {
            if (ctStands[i] != null)
                standIds.Add(ctStands[i].StandID);
        }

        CBStandContent[] cbStands = FindObjectsOfType<CBStandContent>();
        for (int i = 0; i < cbStands.Length; i++)
        {
            if (cbStands[i] != null)
                standIds.Add(cbStands[i].StandID);
        }

        return standIds;
    }

    private void AddFishInputId(int itemId, HashSet<int> fishIds)
    {
        if (itemId <= 0)
            return;

        ItemDataTable itemData = JsonManager.Ins.GetDataByKey<ItemDataTable>(
            itemId,
            item => item.itemId
        );

        if (itemData == null || itemData.itemType1 != (int)EItemType.Fish)
            return;

        fishIds.Add(itemId);
    }



}
