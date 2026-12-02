using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public enum ELanguage
{
    Korean = 0,
    English = 1,
    Chinese = 2,
    Japanese = 3,
}

[Serializable]
public enum EGameData
{
    UserInfo,
    DungeonInfo,
    TownInfo,
    BuildingInfo,
    EquipInfo,
}

[Serializable]
public enum  ENPCState
{
    MoveToStand,
    Pick,
    MoveToCheckout, // 실제 대기열에 등록되기 전 마지막 빈자리 추적
    Pay,
    Exit,
    MoveToCheckoutQueue // 이미 등록된 손님이 줄 안에서 앞으로 이동
}

[Serializable]
public enum  EItemType
{
    Fish = 1,
    Ingredient = 2,// 재료 안에서의 티입2는 (1: 회, 2: 초밥, 3:지은밥, 4:생쌀)
    Weapon = 3,
    Employee = 4,
    Skin = 5,
    Gold = 6,
    Dia  =7,
    Enchant = 8,
}

[Serializable]
public enum EGoodType
{
    Gold = 1,
    Dia = 2,
    Enchant = 3,
}

[Serializable]
public enum EIngredientType
{
    Sashimi = 1,
    Sushi = 2,
    Evenrice = 3,
    Rawrice = 4
}

[Serializable]
public enum  EQuestType
{
    None = 0,
    EnterScene = 1,
    CatchFish = 2,
    ProcessItem = 3,
    HireEmployee = 4,
    UpgradeEmployee = 5,
}

[Serializable]
public enum ETargetType
{
    None = 0,
    Scene = 1,
    Fish = 2,
    Employee = 3,
    Item = 4,
}

[Serializable]
public enum ECollectionType
{
    None = 0,
    Fish = 1,// Type2는 FishID
    Gold = 2,
    Dia = 3,
    Rating = 4,// 평판
    Ingredient = 5, // Type2는 EIngredientType, Type3은 IngredientID
    SushiProduced = 6, // Type2는 초밥 ID, 0은 전체 생산량
    DungeonFishCaught = 7, // Type2는 던전 정산으로 획득한 물고기 ID
    EnterScene = 8, // Type2는 EQuestSceneType
    UnlockStand = 9, // Type2는 StandID, 0은 전체 시설
}

public enum EQuestSceneType
{
    Town = 1,
    Dungeon = 2,
}


[Serializable]
public enum EStoreType
{
    Equipment = 1,   //장비
    Ingredient = 2,  //재료
    Employee = 3,    //장비
    Skin = 4         //장비
}

public enum SettingType
{
    Settings = 1,
    Graphics = 2,
    Service = 3,
    Account = 4,
}

public enum  EmployeeType
{
    None = 0,
    Casher = 1,                         //판매 직원
    ContainerToRice =2,                 //생쌀 운반 직원
    ContainerToSashimi = 3,             //생선 운반 직원
    RiceToSushi = 4,                    //지은밥 운반 직원
    SashimiToSushi = 5,                 //회 운반 직원
    SushiToPlate = 6,                   //초밥 운반 직원
    SashimiToPlate = 7,                 //회 운반 직원
}

public enum EWorkState
{
    Idle = 0,
    MoveToSource = 1,
    WaitAtSource = 2,
    MoveToTarget = 3,
    WaitAtTarget = 4,
    MoveToStandby = 5,
    WaitAtStandby = 6,
    MoveToCheckout = 7,
    ServeAtCheckout = 8,
}

// DataModel의 StandType과 구분되는 운영 시설 분류.
public enum EOperationStandType
{
    Sashimi = 0,
    Rice = 1,
    Assemble = 2,
    Plate = 3,
    Sell = 4,
    Cashier = 5,
    Storage = 6,
}

public enum EquipmentType
{
    Weapon = 0,
}

public enum StandType
{
    CuttingBoard = 0,
    RiceCooker = 1,
    CounterTop = 2,
    DisplayStand = 3,
    SalesStand = 4,
}

public enum Shop_Category_UIState
{
    Stand = 0,
    Equipment = 1,
    Employee = 2,
}

public enum JoystickMode
{
    Floating = 0,
    Fixed = 1,
}

public enum FishState
{
    Patrol = 0,
    Chase = 1,
    Flee = 2,
    AttackDelay = 3,
}

public enum WeaponType
{
    Harpoon = 0,
    HarpoonGun = 1,
    SMG = 2,
}

public enum WeaponKind
{
    Harpoon = 0,
    HarpoonGun = 1,
    SMG = 2,
}

namespace _03_Scripts.UI
{
    public enum MenuType
    {
        Shop = 0,
        Town = 1,
        Dungeon = 2,
    }
}
