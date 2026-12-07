using BackEnd;
using BackEnd.BackndNewtonsoft.Json;
using JetBrains.Annotations;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PBuildingCraft
{
    public string ItemId;
    public int Count;
    public float RemainingSeconds;
    public float CarrySeconds;
}

[Serializable]
public class PBuildingInfo
{
    public Dictionary<string, List<ItemStack>> Materials = new Dictionary<string, List<ItemStack>>();
    public Dictionary<string, List<ItemStack>> Products = new Dictionary<string, List<ItemStack>>();
    public Dictionary<string, PBuildingCraft> Crafts = new Dictionary<string, PBuildingCraft>();
    public Dictionary<string, int> UnlockedStands;
    public int LegacyUnlockedThroughStage;
    public List<ItemStack> PlayerItems = new List<ItemStack>();

    public static string GetKey(int standId) => "D" + standId;

    public void Normalize()
    {
        Materials ??= new Dictionary<string, List<ItemStack>>();
        Products ??= new Dictionary<string, List<ItemStack>>();
        Crafts ??= new Dictionary<string, PBuildingCraft>();
        UnlockedStands ??= new Dictionary<string, int>();
        PlayerItems ??= new List<ItemStack>();
    }

    public void SetProduct(int standId, string itemId, int count)
    {
        var products = new List<ItemStack>();
        if (!string.IsNullOrEmpty(itemId) && count > 0)
            products.Add(new ItemStack { itemId = itemId, count = count });
        Products[GetKey(standId)] = products;
    }

    public Param FormatJsonData()
    {
        var param = new Param();
        param.Add(nameof(Materials), Materials);
        param.Add(nameof(Products), Products);
        param.Add(nameof(Crafts), Crafts);
        param.Add(nameof(UnlockedStands), UnlockedStands);
        param.Add(nameof(LegacyUnlockedThroughStage), LegacyUnlockedThroughStage);
        param.Add(nameof(PlayerItems), PlayerItems);
        return param;
    }
}

//IsDifferent는 해당 값이 다른지 같은지 판단하기위해서 만든겁니다.
//변경된 값만 서버에 전송하거나 할때 사용합니다.

//FormatJsonData는 뒤끝 서버에 저장할때 JSON형태로 변환하기 위해 만든겁니다.

[Serializable]
public class PuserInfo
{
    //경영 플레이어 정보
    public int level = 1;
    public int exp = 0;
    public int gold = 0;
    public int dia = 0;
    public int enchant = 0;
    public int maxCarryCount = 5;
    public int currentStage = 1;
    public Dictionary<string, double> CollectionCounts;
    public bool HasDungeonFish;
    public int MainQuestStep;
    public double MainQuestBaseline;
    public int MainQuestID;
    public int LastCompletedQuestID;

    //던전과 경영에서 공통으로 사용하는 정보
    public Dictionary<string,int> fishContainer = new Dictionary<string, int>();
    public List<PCollectionValue> collectionVelues = new List<PCollectionValue>();
    public Dictionary<string, int> ingredientContainer = new Dictionary<string, int>();

    public void AddGold(int amount)
    {
        if (amount <= 0)
            return;

        gold += amount;
    }

    public void AddExp(int amount)
    {
        if (amount <= 0)
            return;

        exp += amount;

        CheckLevelUp();
    }

    private void CheckLevelUp()
    {
        //이 코드도 나중에 변경이 필요한 부분일듯.
        int needExp = level * 100;

        while (exp >= needExp)
        {
            exp -= needExp;
            level++;

            needExp = level * 100;
        }
    }

    public void AddFish(string fishId, int count)
    {
        string madeKey = "D" + fishId;
        if (string.IsNullOrEmpty(madeKey)) return;
        if (count <= 0) return;

        if (fishContainer.ContainsKey(madeKey))
            fishContainer[madeKey] = (int)fishContainer[madeKey] + count;
        else
            fishContainer[madeKey] = count;
    }

    public int GetFishCount(string fishId)
    {
        string madeKey = "D" + fishId;
        if (string.IsNullOrEmpty(madeKey)) return 0;

        if (fishContainer.TryGetValue(madeKey, out int value))
            return System.Convert.ToInt32(value);

        return 0;
    }

    public bool RemoveFish(string fishId, int count)
    {
        string madeKey = "D" + fishId;
        if (string.IsNullOrEmpty(madeKey))
            return false;

        if (count <= 0)
            return false;

        if (fishContainer == null)
            return false;

        if (!fishContainer.TryGetValue(madeKey, out int currentCount))
            return false;

        if (currentCount < count)
            return false;

        currentCount -= count;

        if (currentCount <= 0)
            fishContainer.Remove(madeKey);
        else
            fishContainer[madeKey] = currentCount;

        return true;
    }

    public void SetCollectionValue(ETargetType targetType, EQuestType questType, int targetId, int value)
    {
        if (targetType == ETargetType.None)
            return;

        if (questType == EQuestType.None)
            return;

        if (targetId <= 0)
            return;

        if (value <= 0)
            return;

        if (collectionVelues == null)
            collectionVelues = new List<PCollectionValue>();

        PCollectionValue data = collectionVelues.Find(x =>
        x.targetType == targetType &&
        x.questType == questType &&
        x.targetId == targetId
    );

        if (data != null)
        {
            data.value += value;
        }
        else
        {
            collectionVelues.Add(new PCollectionValue
            {
                targetType = targetType,
                questType = questType,
                targetId = targetId,
                value = value
            });
        }
    }

    public int GetCollectionValue(ETargetType targetType, EQuestType questType, int id)
    {
        if(collectionVelues == null)
            return 0;

        PCollectionValue data = collectionVelues.Find(x =>
        x.targetType == targetType &&
        x.questType == questType &&
        x.targetId == id);

        if (data == null)
            return 0;

        return data.value; 
    }

    public bool IsDifferent(PuserInfo other)
    {
        if (other == null) return true;

        if (level != other.level) return true;
        if (gold != other.gold) return true;
        if (dia != other.dia) return true;
        if (exp != other.exp) return true;
        if (enchant != other.enchant) return true;
        if (maxCarryCount != other.maxCarryCount) return true;
        if(currentStage != other.currentStage) return true;
        if (HasDungeonFish != other.HasDungeonFish) return true;
        if (MainQuestStep != other.MainQuestStep || MainQuestBaseline != other.MainQuestBaseline) return true;
        if( MainQuestID != other.MainQuestID || LastCompletedQuestID != other.LastCompletedQuestID ) return true;
        if ((CollectionCounts == null) != (other.CollectionCounts == null)) return true;
        if (CollectionCounts != null)
        {
            if (CollectionCounts.Count != other.CollectionCounts.Count) return true;
            foreach (var entry in CollectionCounts)
                if (!other.CollectionCounts.TryGetValue(entry.Key, out double count) || entry.Value != count)
                    return true;
        }

        if (fishContainer == null && other.fishContainer != null) return true;
        if (fishContainer != null && other.fishContainer == null) return true;

        if (fishContainer != null && other.fishContainer != null)
        {
            if (fishContainer.Count != other.fishContainer.Count)
                return true;

            foreach (var pair in fishContainer)
            {
                if (!other.fishContainer.TryGetValue(pair.Key, out int otherValue))
                    return true;

                if (pair.Value != otherValue)
                    return true;
            }
        }

        if( ingredientContainer == null && other.ingredientContainer != null ) return true;
        if( ingredientContainer != null && other.ingredientContainer == null ) return true;

        if( ingredientContainer != null && other.ingredientContainer != null )
        {
            if( ingredientContainer.Count != other.ingredientContainer.Count )
                return true;

            foreach( var pair in ingredientContainer )
            {
                if( other.ingredientContainer.TryGetValue( pair.Key, out int otherValue ) == false || pair.Value != otherValue )
                    return true;
            }
        }

        if (collectionVelues == null && other.collectionVelues != null) return true;
        if (collectionVelues != null && other.collectionVelues == null) return true;

        if (collectionVelues != null && other.collectionVelues != null)
        {
            if (collectionVelues.Count != other.collectionVelues.Count)
                return true;

            for (int i = 0; i < collectionVelues.Count; i++)
            {
                var a = collectionVelues[i];
                var b = other.collectionVelues[i];

                if (a.targetType != b.targetType) return true;
                if (a.questType != b.questType) return true;
                if (a.targetId != b.targetId) return true;
                if (a.value != b.value) return true;
            }
        }

        return false;
    }

    public Param FormatJsonData()
    {
        Param p = new Param();
        p.Add("level", level);
        p.Add("exp", exp);
        p.Add("gold", gold);
        p.Add("enchant", enchant);
        p.Add("dia", dia);
        p.Add("maxCarryCount", maxCarryCount);
        p.Add("currentStage", currentStage);
        p.Add("fishContainer", fishContainer);//딕셔너리
        p.Add("collectionVelues", collectionVelues);//리스트
        p.Add(nameof(CollectionCounts), CollectionCounts);
        p.Add(nameof(HasDungeonFish), HasDungeonFish);
        p.Add(nameof(MainQuestStep), MainQuestStep);
        p.Add(nameof(MainQuestBaseline), MainQuestBaseline);
        p.Add( nameof( MainQuestID ), MainQuestID );
        p.Add( nameof( LastCompletedQuestID ), LastCompletedQuestID );
        p.Add( "ingredientContainer", ingredientContainer );

        return p;
    }
}

[Serializable]
public class PDungeonInfo
{
    //던전에서만 사용하는 변수
    public int HP = 100;
    public int Speed = 0;
    public int Attack = 10;
    public int HPRegen = 0;
    public int Oxygen = 100;

    public void Damaged(int amount)
    {
        if (amount <= 0)
            return;

        Oxygen -= amount;
    }

    public void Heal(int amount)
    {
        if (amount <= 0)
            return;

        HP += amount;
    }
    
    public bool IsDifferent( PDungeonInfo other )
    {
        if( other == null )
            return true;

        return HP != other.HP
            || Speed != other.Speed
            || Attack != other.Attack
            || HPRegen != other.HPRegen
            || Oxygen != other.Oxygen;
    }

    public Param FormatJsonData()
    {
        Param p = new Param();
        p.Add("HP", HP);
        p.Add("Speed", Speed);
        p.Add("Attack", Attack);
        p.Add("HPRegen", HPRegen);
        p.Add("Oxygen", Oxygen);
        return p;
    }

}

[Serializable]
public class PEquipInfo
{
    //무기레벨 정보 키값 D+id, 벨류 레벨(0이면 구매만 한경우, -1이든 키값도 없으면 구매도 안한 경우로 처리)
    public Dictionary<string, int > WeaponLevelData = new Dictionary<string, int>(); 

    //스킨을 보유하면 아이디를 숫자로 넣어줌 이렇게 하는 이유는 데이터를 저장할때 딕셔너리가 품이 더들어가서 단순히 숫자만 저장하기위함.
    public List<int> SkinEquipData = new List<int>();  

    //직원 레벨 정보, 키값 D+id, 벨류 레벨(0이면 구매만 한경우, -1 혹은 키값 없으면 구매도 안한경우)
    public Dictionary<string, int> EmployeeLevelData =  new Dictionary<string, int>();

    //장착하고 있는 장비,
    public int EquipWeapon = 0;

    //사용하고 있는 직원 그 직원이 몇명인지도 필요하고,
    public Dictionary<string, int> haveEmploies = new Dictionary<string, int>();

    //사용하고 있는 스킨,
    public int EquipSKin = 0;

    
    public bool TryGetWeaponLevel( int itemID, out int level )
    {
        level = -1;
        if( itemID <= 0 || WeaponLevelData == null )
            return false;

        if( WeaponLevelData.TryGetValue( "D" + itemID, out int savedLevel ) == false || savedLevel < 0 )
            return false;

        level = savedLevel;
        return true;
    }

    public void WeaponLevelUp(int id , int count)
    {
        string strKey = string.Format("D{0}", id);

        if(WeaponLevelData.ContainsKey(strKey) == false)
        {
            WeaponLevelData.Add(strKey, count);
        }
        else
        {
            if (WeaponLevelData.TryGetValue(strKey, out int level) == false)
                WeaponLevelData[strKey] = count;
            else
                WeaponLevelData[strKey] += count;
        }
    }

    public void EmployeeLevelUP(int _id, int _count)
    {
        string strKey = string.Format("D{0}", _id);

        if(EmployeeLevelData.ContainsKey(strKey)  == false)
        {
            EmployeeLevelData.Add(strKey, _count);
        }
        else
        {
            if (EmployeeLevelData.TryGetValue(strKey, out int level) == false)
                EmployeeLevelData[strKey] = 0;
            else
                EmployeeLevelData[strKey] += _count;
        }
    }

    public void AddEmployee(int _id, int _count)
    {
        string strKey = string.Format("D{0}", _id);

        if(haveEmploies.ContainsKey(strKey) == false)
        {
            haveEmploies.Add(strKey, _count);
        }
        else
        {
            if (haveEmploies.TryGetValue(strKey, out int count) == false)
                haveEmploies[strKey] = _count;
            else
                haveEmploies[strKey] += _count;
        }
    }

    public bool IsDifferent(PEquipInfo other)
    {
        if (other == null)
            return true;

        if( EquipWeapon != other.EquipWeapon )
            return true;

        if( EquipSKin != other.EquipSKin )
            return true;

        if (IsDifferentLevelData(WeaponLevelData, other.WeaponLevelData))
            return true;

        if (IsDifferentLevelData(EmployeeLevelData, other.EmployeeLevelData))
            return true;

        if( IsDifferentLevelData( haveEmploies, other.haveEmploies ) )
            return true;

        // 스킨은 보유 여부만 비교하므로 순서는 무시한다.
        HashSet<int> skinIDs = SkinEquipData != null ? new HashSet<int>(SkinEquipData) : new HashSet<int>();
        HashSet<int> otherSkinIDs = other.SkinEquipData != null ? new HashSet<int>(other.SkinEquipData) : new HashSet<int>();

        return skinIDs.SetEquals(otherSkinIDs) == false;
    }

    bool IsDifferentLevelData(Dictionary<string, int> data, Dictionary<string, int> other)
    {
        int count = data != null ? data.Count : 0;
        int otherCount = other != null ? other.Count : 0;

        if (count != otherCount)
            return true;

        if (count == 0)
            return false;

        foreach (var pair in data)
        {
            if (other.TryGetValue(pair.Key, out int level) == false)
                return true;

            if (pair.Value != level)
                return true;
        }

        return false;
    }

    public Param FormatJsonData()
    {
        Param p = new Param();
        p.Add("WeaponLevelData", WeaponLevelData);
        p.Add( nameof( EquipWeapon ), EquipWeapon );
        p.Add( nameof( EquipSKin ), EquipSKin );
        p.Add("SkinEquipData", SkinEquipData);
        p.Add("EmployeeLevelData", EmployeeLevelData);
        p.Add( "haveEmploies", haveEmploies );
        return p;
    }

}

[Serializable]
public class PCollectionValue
{
    public ETargetType targetType;
    public EQuestType questType;
    public int targetId;
    public int value;
}

public static class CloneUtil
{
    public static T DeepClone<T>(T source)
    {
        if (source == null) return default;
        // 장비의 List<int>를 뒤끝 내장 JSON 역직렬화로 복원할 때 발생하는 오류를 피한다.
        if( source is PEquipInfo )
            return Newtonsoft.Json.JsonConvert.DeserializeObject<T>( Newtonsoft.Json.JsonConvert.SerializeObject( source ) );

        string json = JsonConvert.SerializeObject(source);
        return JsonConvert.DeserializeObject<T>(json);
    }
}
