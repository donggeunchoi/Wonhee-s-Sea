# PMEmployeeFixtures.cs

원본 파일 `Docs/QualityChecks/PMEmployeeFixtures.cs.txt`

원본 SHA256 `83FAB05094666723FA856A2FF6EFD3EE73E9F1954E13F39DC9B1FAF9E15101A5`

```csharp
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class PMEmployeeFixtures
{
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, BindingFlags.Instance | BindingFlags.NonPublic ).SetValue( owner, value );
    public static void Run( Action<bool, string> check )
    {
        var spawner = UnityEngine.Object.FindObjectOfType<EmployeeSpawner>();
        check( spawner != null && spawner.enabled, "Real town employee spawner initialized" );
        var method = typeof( EmployeeSpawner ).GetMethod( "TryCreateEmployee", BindingFlags.Instance | BindingFlags.NonPublic );
        object[] args = { 70001, null };
        check( ( bool ) method.Invoke( spawner, args ), "Actual employee prefab initialized with chart route" );
        var employee = ( Employee ) args[ 1 ];
        var inventory = employee.GetComponent<Inventory>();
        try
        {
            employee.gameObject.SetActive( false );
            check( inventory.GetPickupDebugInfo( "30000" ).Contains( "AssetManager:True" ), "Spawner supplies real item asset manager" );
            check( inventory.TryAdd( "30000", 1 ) && inventory.VisualCount == 1, "Actual employee displays carried item prefab" );
            check( inventory.TryRemove( "30000", 1 ) && inventory.VisualCount == 0, "Employee removes carried visual" );
            var obj = new GameObject( "PM source fixture" );
            obj.SetActive( false );
            var source = obj.AddComponent<CTStandContent>();
            var data = new PBuildingInfo();
            var production = new BuildingProduction( data, 1, null, new List<StandRecipeInputData>(), false, 10, false );
            production.OutputItemId = "30000";
            production.OutputCount = 1;
            Set( source, "production", production );
            Set( source, "useWorldStack", false );
            try
            {
                check( source.TryReserveItem( inventory, "30000" ), "Reservation accepts single output" );
                check( source.GetAvailableCount( "30000" ) == 0 && production.OutputCount == 1 && inventory.CountOf( "30000" ) == 1, "Reservation keeps source stock and hides availability" );
                check( !source.TryReserveItem( inventory, "30000" ), "Duplicate reservation rejected" );
                check( !source.TryCompleteDelivery( inventory, "30000", () => false ), "Rejected delivery reports failure" );
                check( production.OutputCount == 1 && source.GetAvailableCount( "30000" ) == 0 && inventory.CountOf( "30000" ) == 1, "Rejected delivery restores reservation and quantity" );
                source.CancelReservation( inventory );
                source.CancelReservation( inventory );
                check( production.OutputCount == 1 && source.GetAvailableCount( "30000" ) == 1 && inventory.CountOf( "30000" ) == 0, "Repeated cancellation preserves source and removes shadow item" );
                check( source.TryReserveItem( inventory, "30000" ), "Cancelled output can be reserved again" );
                int deposited = 0;
                check( source.TryCompleteDelivery( inventory, "30000", () => { if( !inventory.TryRemove( "30000", 1 ) ) return false; deposited++; return true; } ), "Accepted delivery completes" );
                check( production.OutputCount == 0 && inventory.CountOf( "30000" ) == 0 && deposited == 1, "Delivery conserves one item across source carrier target" );
                check( !source.TryCompleteDelivery( inventory, "30000", () => { deposited++; return true; } ) && deposited == 1, "Duplicate delivery cannot grant another item" );
            }
            finally { UnityEngine.Object.DestroyImmediate( obj ); }
            var recipe = new StandRecipeData { outputItemId = 30000, outputCount = 1, ProcessTime = 10f };
            var inputs = new List<StandRecipeInputData> { new StandRecipeInputData { inputItemId1 = 20000, inputCount = 1 } };
            production = new BuildingProduction( data, 2, recipe, inputs, false, 10, true );
            production.Inputs[ "20000" ] = 3;
            check( production.TryStart() && production.Inputs[ "20000" ] == 2, "Production reserves exact recipe input" );
            check( !production.Advance( 4f ), "Partial production has no output" );
            production.Capture( data, 2 );
            check( data.Crafts[ "D2" ].RemainingSeconds == 6f, "Capture retains exact remaining duration" );
            production.Advance( 1f );
            check( data.Crafts[ "D2" ].RemainingSeconds == 6f, "Captured craft is independent from live queue" );
            var restored = new BuildingProduction( data, 2, recipe, inputs, false, 10, true );
            check( restored.IsProcessing && restored.Inputs[ "20000" ] == 2 && restored.OutputCount == 0, "Snapshot restores active craft and unconsumed input" );
            restored.Capture( data, 2 );
            check( data.Crafts[ "D2" ].RemainingSeconds == 6f, "Restoration preserves duration without double input charge" );
        }
        finally { UnityEngine.Object.DestroyImmediate( employee.gameObject ); }
    }
}
#endif

```
