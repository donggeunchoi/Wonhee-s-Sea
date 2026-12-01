using System.Collections;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

public class UserManager : Singleton<UserManager>
{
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
    private bool applicationPaused;
    private bool skipProductionFrame;
    private float productionCheckpointTime;
    private const float ProductionCheckpointInterval = 10f;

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
        AdvanceMainQuest();
    }

    internal MainQuestData ActiveMainQuest =>
        userInfo.MainQuestStep > 0 && userInfo.MainQuestStep <= MainQuestData.StageOne.Length
            ? MainQuestData.StageOne[userInfo.MainQuestStep - 1]
            : null;

    internal double GetMainQuestProgress(MainQuestData quest)
        => System.Math.Max(0, GetMainQuestCount(quest) - userInfo.MainQuestBaseline);

    private double GetMainQuestCount(MainQuestData quest)
        => quest.Goal == MainQuestGoal.CatchFish
            ? GetCollectedCount(ECollectionType.DungeonFishCaught, quest.ItemId)
            : GetCollectedCount(ECollectionType.SushiProduced, quest.ItemId);

    private void SetMainQuestBaseline()
    {
        var quest = ActiveMainQuest;
        userInfo.MainQuestBaseline = quest != null && quest.Cumulative == 0 ? GetMainQuestCount(quest) : 0;
    }

    internal void AdvanceMainQuest()
    {
        bool rewarded = false;
        var quest = ActiveMainQuest;
        while (quest != null && GetMainQuestProgress(quest) >= quest.Target &&
               userInfo.gold <= int.MaxValue - MainQuestData.GoldReward)
        {
            userInfo.MainQuestStep++;
            SetMainQuestBaseline();
            AddGold(MainQuestData.GoldReward);
            rewarded = true;
            quest = ActiveMainQuest;
        }

        if (rewarded)
            OnResources.OnNext(true);
        OnMainQuestChanged.OnNext(Unit.Default);
    }

    internal void InitializeTownCollections()
    {
        if (townCollectionsInitialized)
            return;

        townCollectionsInitialized = true;
        if (legacyBuilding || (legacyUser && missingBuildingRow))
            buildingInfo.LegacyUnlockedThroughStage = Mathf.Max(1, userInfo.currentStage);

        legacyBuilding = false;
        missingBuildingRow = false;
        SeedCollection(userInfo.fishContainer, ECollectionType.Fish);
        SeedCollection(userInfo.ingredientContainer, ECollectionType.Ingredient);
        if (userInfo.MainQuestStep == 0)
        {
            userInfo.MainQuestStep = 1;
            SetMainQuestBaseline();
        }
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
        if (amount <= 0 || userInfo.gold > int.MaxValue - amount)
            return;

        userInfo.AddGold(amount);
        RecordCollection(ECollectionType.Gold, amount);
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
        if (backend == null || stand == null || IsStandUnlocked(stand.standId) ||
            !MeetsStandRequirements(inputs, useSecondInput) || !ConsumeGood(EGoodType.Gold, stand.cost))
            return false;

        buildingInfo.UnlockedStands ??= new Dictionary<string, int>();
        buildingInfo.UnlockedStands[PBuildingInfo.GetKey(stand.standId)] = 1;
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
        if( employee == null )
            return false;

        if( employee.itemType2 != ( int ) EmployeeType.Casher )
            return true;

        if( count != 1 )
            return false;

        foreach( var item in items )
        {
            if( item != null && item.itemType1 == ( int ) EItemType.Employee &&
                item.itemType2 == ( int ) EmployeeType.Casher &&
                equipInfo.haveEmploies != null &&
                equipInfo.haveEmploies.TryGetValue( "D" + item.itemId, out int owned ) && owned > 0 )
                return false;
        }

        return true;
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

    public bool TryEquipWeapon( int itemID )
    {
        if( equipInfo == null || equipInfo.EquipWeapon == itemID || equipInfo.TryGetWeaponLevel( itemID, out _ ) == false )
            return false;

        equipInfo.EquipWeapon = itemID;
        return true;
    }

    public bool TryUpgradeWeapon( int itemID, int cost )
    {
        if( equipInfo == null || equipInfo.TryGetWeaponLevel( itemID, out int level ) == false || level == int.MaxValue )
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
                return true;
            }
            case EGoodType.Enchant:
            {
                if( userInfo.enchant < cost )
                    return false;

                userInfo.enchant -= cost;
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
