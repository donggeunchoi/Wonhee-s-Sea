# PMProductionRuntime.cs

원본 파일 `Docs/QualityChecks/PMProductionRuntime.cs.txt`

원본 SHA256 `1AB8C2EED0915DB428D2AB7128E788CDD8F381DD412A599426615B2397FD782D`

```csharp
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using BackEnd;
using UnityEngine;

public struct PMProductionState
{
    public int input;
    public int output;
    public float remaining;
    public bool processing;
    public double collected;
}

public static class PMProductionRuntime
{
    static BuildingProduction production;
    static StandRecipeData recipe;
    static List<StandRecipeInputData> inputs;
    public static int StandID => recipe.standId;
    public static int OutputID => recipe.outputItemId;
    public static int InputID => inputs[ 0 ].inputItemId1;
    public static int InputPerCraft => inputs[ 0 ].inputCount;
    public static float Duration => recipe.ProcessTime;

    public static void Bind()
    {
        var recipes = JsonManager.Ins.GetJson<StandRecipeData>().FindAll( row => row.outputItemId >= 20000 && row.outputItemId < 30000 && row.outputCount == 1 && row.ProcessTime >= 1 );
        recipes.Sort( ( left, right ) => left.standId.CompareTo( right.standId ) );
        if( recipes.Count == 0 ) throw new Exception( "No real sashimi recipe fixture" );
        recipe = recipes[ recipes.Count - 1 ];
        inputs = JsonManager.Ins.GetJson<StandRecipeInputData>().FindAll( row => row.recipeId == recipe.recipeId );
        if( inputs.Count != 1 || inputs[ 0 ].inputCount <= 0 ) throw new Exception( "Recipe fixture input shape changed" );
        production = UserManager.Ins.GetBuildingProduction( recipe.standId, recipe, inputs, false, 10, true );
    }
    public static void Seed()
    {
        UserManager.Ins.LoadBuildingInfo( new PBuildingInfo() );
        Bind();
        production.Inputs[ InputID.ToString() ] = InputPerCraft * 3;
        var item = JsonManager.Ins.GetJson<ItemDataTable>().Find( row => row.itemId == OutputID );
        UserManager.Ins.userInfo.CollectionCounts?.Remove( "C" + ( int ) ECollectionType.Ingredient + "_" + item.itemType2 + "_" + OutputID );
    }
    public static bool Start() => production.TryStart();
    public static bool Advance( float elapsed ) => production.Advance( elapsed );
    public static PBuildingInfo Capture()
    {
        UserManager.Ins.CaptureBuildingInfo();
        return CloneUtil.DeepClone( UserManager.Ins.buildingInfo );
    }
    public static PMProductionState State( PBuildingInfo building = null, PuserInfo user = null )
    {
        building = building ?? Capture();
        user = user ?? UserManager.Ins.userInfo;
        var result = new PMProductionState();
        string key = PBuildingInfo.GetKey( StandID );
        if( building.Materials.TryGetValue( key, out var materials ) ) foreach( var item in materials ) if( item.itemId == InputID.ToString() ) result.input += item.count;
        if( building.Products.TryGetValue( key, out var products ) ) foreach( var item in products ) if( item.itemId == OutputID.ToString() ) result.output += item.count;
        if( building.Crafts.TryGetValue( key, out var craft ) && craft != null ) { result.processing = true; result.remaining = craft.RemainingSeconds; }
        var itemData = JsonManager.Ins.GetJson<ItemDataTable>().Find( row => row.itemId == OutputID );
        string collectionKey = "C" + ( int ) ECollectionType.Ingredient + "_" + itemData.itemType2 + "_" + OutputID;
        if( user.CollectionCounts != null && user.CollectionCounts.TryGetValue( collectionKey, out double count ) ) result.collected = count;
        return result;
    }
}

public static class PMProductionTransport
{
    public static bool RejectNext;
    public static bool HoldSuccess;
    public static int Requests;
    public static readonly List<Action> Held = new List<Action>();
    public static void Enqueue( SendQueue.SendQueueDelegate1<List<TransactionValue>> send, List<TransactionValue> transactions, Action<BackendReturnObject> callback )
    {
        Requests++;
        if( RejectNext )
        {
            RejectNext = false;
            var invalid = new Param(); invalid.Add( "qa", 1 );
            transactions.Add( TransactionValue.SetUpdate( "PM_QA_TABLE_MUST_NOT_EXIST", new Where(), invalid ) );
        }
        SendQueue.Enqueue( send, transactions, reply =>
        {
            if( HoldSuccess && reply != null && reply.IsSuccess() ) { Held.Add( () => callback( reply ) ); return; }
            callback( reply );
        } );
    }
}
#endif

```
