using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[InitializeOnLoad]
public static class FullGameAudit
{
    const string KEY = "FullGameAudit20261207";
    const string DIR = "QualityResults/FullGame20261207";
    static readonly BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly List<string> report = new List<string>();
    static int frames;
    static int components;
    static int missing;
    static int runtimeExceptions;
    static FullGameAudit()
    {
        EditorApplication.update += () =>
        {
            if( !SessionState.GetBool( KEY, false ) || !EditorApplication.isPlaying || ++frames < 20 )
                return;
            SessionState.SetBool( KEY, false );
            Logic();
        };
        Application.logMessageReceived += ( text, trace, type ) =>
        {
            if( type == LogType.Exception )
                runtimeExceptions++;
        };
    }
    static object Get( object owner, string name ) => owner.GetType().GetField( name, flags ).GetValue( owner );
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, flags ).SetValue( owner, value );
    static object Call( object owner, string name, params object[] args ) => owner.GetType().GetMethod( name, flags ).Invoke( owner, args );
    static void Check( bool pass, string text ) => report.Add( ( pass ? "PASS " : "ISSUE " ) + text );
    static void Case( string name, Action action )
    {
        try { report.Add( "CASE " + name ); action(); }
        catch( Exception ex ) { report.Add( "TEST_ERROR " + name + " " + ex.GetBaseException() ); }
    }
    public static void Run()
    {
        Directory.CreateDirectory( DIR );
        foreach( var scene in EditorBuildSettings.scenes.Where( item => item.enabled ) )
        {
            var loaded = EditorSceneManager.OpenScene( scene.path );
            foreach( var root in loaded.GetRootGameObjects() )
                References( root, scene.path );
        }
        foreach( string guid in AssetDatabase.FindAssets( "t:Prefab", new[] { "Assets/05 Prefabs", "Assets/Resources" } ) )
        {
            string path = AssetDatabase.GUIDToAssetPath( guid );
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path );
            if( prefab != null ) References( prefab, path );
        }
        report.Add( "REFERENCE_COMPONENTS " + components + " MISSING_OR_REQUIRED " + missing );
        File.WriteAllLines( DIR + "/references.txt", report );
        report.Clear();
        EditorSceneManager.NewScene( NewSceneSetup.EmptyScene );
        SessionState.SetBool( KEY, true );
        EditorApplication.isPlaying = true;
    }
    static void References( GameObject root, string path )
    {
        foreach( var component in root.GetComponentsInChildren<Component>( true ) )
        {
            if( component == null ) { missing++; report.Add( "MISSING_SCRIPT " + path ); continue; }
            components++;
            var serialized = new SerializedObject( component );
            var property = serialized.GetIterator();
            while( property.NextVisible( true ) )
            {
                if( property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceInstanceIDValue != 0 && property.objectReferenceValue == null )
                {
                    missing++;
                    report.Add( "MISSING_REFERENCE " + path + " / " + component.name + " / " + component.GetType().Name + "." + property.propertyPath );
                }
            }
            string[] required = null;
            switch( component.GetType().Name )
            {
                case "DungeonManager": required = new[] { "_player", "_resultUI" }; break;
                case "DungeonUI": required = new[] { "depthCalculator", "depthText" }; break;
                case "DungeonResultUI": required = new[] { "_panel", "_totalCountText", "_totalWeightText" }; break;
                case "FishSpawner": required = new[] { "_player", "_depthCalculator" }; break;
                case "ReturnUI": required = new[] { "_dungeonManager", "_depthCalculator", "_returnPanel" }; break;
                case "CustomerSpawner": required = new[] { "customerPrefab", "checkoutStand", "exitPoint", "customersContainer", "pathFinding" }; break;
                case "PlayerInteractStand": required = new[] { "inventory" }; break;
            }
            if( required == null ) continue;
            foreach( string field in required )
            {
                var item = serialized.FindProperty( field );
                if( item != null && item.propertyType == SerializedPropertyType.ObjectReference && item.objectReferenceValue == null )
                {
                    missing++;
                    report.Add( "UNASSIGNED_REQUIRED " + path + " / " + component.name + " / " + component.GetType().Name + "." + field );
                }
            }
        }
    }
    static void Logic()
    {
        var json = new GameObject( "QA JsonManager" ).AddComponent<JsonManager>();
        var user = new GameObject( "QA UserManager" ).AddComponent<UserManager>();
        user.enabled = false;
        report.Add( "OFFLINE_ONLY no BackendManager, no login, no server writes; existing chart cache is read-only" );
        Case( "Inventory capacity and payment rollback", () =>
        {
            var inv = new GameObject( "QA Inventory" ).AddComponent<Inventory>();
            Check( inv.SetCarryCapacity( 2, 3 ), "inventory capacity configured" );
            Check( !inv.TryAdd( "20001", 7 ) && inv.CountOf( "20001" ) == 0, "capacity overflow rejects whole add" );
            Check( inv.TryAdd( "20001", 6 ) && inv.CountOf( "20001" ) == 6, "exact capacity accepted" );
            Check( !inv.TryRemoveAndApply( "20001", 2, () => false ) && inv.CountOf( "20001" ) == 6, "failed side effect restores item count" );
            Check( inv.TryRemove( "20001", 2 ) && inv.CountOf( "20001" ) == 4, "successful removal changes exact amount" );
        } );
        var items = json.GetJson<ItemDataTable>();
        var fish = json.GetJson<FishData>();
        var stores = json.GetJson<StoreData>();
        var ingredients = json.GetJson<IngredientData>();
        var stands = json.GetJson<StandData>();
        var recipes = json.GetJson<StandRecipeData>();
        var inputs = json.GetJson<StandRecipeInputData>();
        var displays = json.GetJson<DisplayStandData>();
        var quests = json.GetJson<QuestData>();
        report.Add( $"CACHED_CHART_ROWS items={items.Count} fish={fish.Count} stores={stores.Count} ingredients={ingredients.Count} stands={stands.Count} recipes={recipes.Count} inputs={inputs.Count} displays={displays.Count} quests={quests.Count}" );
        Case( "Chart reference integrity", () =>
        {
            Check( items.Count > 0 && fish.Count > 0 && stores.Count > 0, "existing read-only chart cache available" );
            foreach( var store in stores ) Check( items.Exists( item => item.itemId == store.targetId ) && store.sellCost >= 0, "store target/cost " + store.storeId );
            foreach( var display in displays ) Check( stands.Exists( item => item.standId == display.standId ) && items.Exists( item => item.itemId == display.sellingitem ), "display references " + display.standId );
            foreach( var recipe in recipes ) Check( stands.Exists( item => item.standId == recipe.standId ) && items.Exists( item => item.itemId == recipe.outputItemId ) && inputs.Exists( item => item.recipeId == recipe.recipeId ), "recipe references " + recipe.recipeId );
        } );
        Case( "Checkout success and overflow", () =>
        {
            var price = ingredients.Find( item => item.cost > 0 );
            if( price == null ) { report.Add( "NOT_RUN checkout no cached price" ); return; }
            var checkout = new GameObject( "QA Checkout" ).AddComponent<CheckoutStand>();
            var inv = new GameObject( "QA Buyer" ).AddComponent<Inventory>();
            inv.SetCarryCapacity( 1, 5 );
            inv.TryAdd( price.ingredientId.ToString(), 2 );
            user.userInfo.gold = 0;
            Check( checkout.TryPay( inv, price.ingredientId.ToString(), 1 ) && user.userInfo.gold == price.cost && inv.CountOf( price.ingredientId.ToString() ) == 1, "payment removes owned item and credits exact price" );
            user.userInfo.gold = int.MaxValue;
            Check( !checkout.TryPay( inv, price.ingredientId.ToString(), 1 ) && inv.CountOf( price.ingredientId.ToString() ) == 1 && user.userInfo.gold == int.MaxValue, "gold overflow preserves customer inventory" );
        } );
        Case( "Purchasing upgrade and equip", () =>
        {
            var store = stores.Find( entry => items.Exists( item => item.itemId == entry.targetId && item.itemType1 == ( int ) EItemType.Weapon ) && entry.sellCost > 0 );
            if( store == null ) { report.Add( "NOT_RUN no cached weapon store" ); return; }
            user.userInfo.gold = store.sellCost - 1;
            Check( !user.TryPurchaseStoreItem( store.storeId ), "insufficient gold cannot purchase" );
            user.userInfo.gold = store.sellCost;
            Check( user.TryPurchaseStoreItem( store.storeId ) && user.userInfo.gold == 0, "purchase owns weapon and consumes exact gold" );
            user.userInfo.gold = store.sellCost;
            Check( !user.TryPurchaseStoreItem( store.storeId ) && user.userInfo.gold == store.sellCost, "duplicate weapon rejection refunds reserved gold" );
            int gold = user.userInfo.gold;
            user.userInfo.enchant = 100;
            Check( user.TryUpgradeWeapon( store.targetId, 10 ) && user.userInfo.enchant == 90 && user.userInfo.gold == gold, "upgrade consumes enchant instead of gold" );
            Check( user.TryEquipWeapon( store.targetId ), "owned weapon equip accepted" );
            Check( !user.TryEquipWeapon( -1 ), "invalid weapon equip rejected" );
        } );
        Case( "Production materials progress and capture", () =>
        {
            var recipe = recipes.Find( item => item.outputCount > 0 && item.outputCount <= 20 && inputs.Exists( entry => entry.recipeId == item.recipeId ) );
            if( recipe == null ) { report.Add( "NOT_RUN no cached production recipe" ); return; }
            var data = new PBuildingInfo(); data.Normalize();
            var rows = inputs.FindAll( item => item.recipeId == recipe.recipeId );
            var type = typeof( UserManager ).Assembly.GetType( "BuildingProduction" );
            object production = Activator.CreateInstance( type, flags, null, new object[] { data, recipe.standId, recipe, rows, true, 20, false }, null );
            Check( !( bool ) Call( production, "TryStart" ), "production cannot start without materials" );
            var stock = ( Dictionary<string, int> ) Get( production, "Inputs" );
            foreach( var input in rows )
            {
                foreach( int id in new[] { input.inputItemId1, input.inputItemId2 } )
                {
                    if( id <= 0 || input.inputCount <= 0 ) continue;
                    string key = id.ToString(); stock.TryGetValue( key, out int old ); stock[ key ] = old + input.inputCount;
                }
            }
            Check( ( bool ) Call( production, "TryStart" ), "valid materials begin production" );
            Check( !( bool ) Call( production, "TryStart" ), "production cannot double start" );
            Call( production, "Advance", recipe.ProcessTime + 0.1f );
            Check( ( int ) Get( production, "OutputCount" ) == recipe.outputCount, "completion produces exact recipe count" );
            Call( production, "Capture", data, recipe.standId );
            object restored = Activator.CreateInstance( type, flags, null, new object[] { data, recipe.standId, recipe, rows, true, 20, false }, null );
            Check( ( int ) Get( restored, "OutputCount" ) == recipe.outputCount, "captured production reload preserves output" );
        } );
        Case( "Dungeon weight and loss", () =>
        {
            var entry = fish.Find( item => item.weight > 0f && item.weight <= 20f );
            if( entry == null ) { report.Add( "NOT_RUN no cached fish" ); return; }
            var inventory = new GameObject( "QA Dive inventory" ).AddComponent<PlayerInventory>();
            int expected = Mathf.FloorToInt( 20f / entry.weight );
            for( int i = 0; i < expected + 1; i++ ) inventory.AddFish( entry.fishId );
            Check( inventory.FishList.Count == expected && inventory.CurrentWeight <= inventory.MaxWeight + 0.001f, "fish weight capacity rejects overflow" );
            inventory.LoseFishPercent( 0.9f );
            Check( inventory.FishList.Count == expected - Mathf.Max( 1, Mathf.FloorToInt( expected * 0.9f ) ), "death loses configured ninety percent with minimum one" );
        } );
        Case( "Dungeon stats oxygen and save detection", () =>
        {
            var root = new GameObject( "QA Dive stats" );
            var stats = root.AddComponent<PlayerStats>(); stats.Init( null );
            float hp = stats.CurrentHp; stats.TakeDamage( 10 ); stats.TakeDamage( 10 );
            Check( stats.CurrentHp == hp - 10, "invincibility prevents duplicate hit in same window" );
            var oxygen = root.AddComponent<PlayerOxygen>(); oxygen.Init( null );
            float air = oxygen.CurrentOxygen; Call( oxygen, "TickDrain", 2f );
            Check( oxygen.CurrentOxygen == air - 3f, "oxygen timed drain uses configured tick" );
            oxygen.AddOxygen( float.MaxValue );
            Check( oxygen.CurrentOxygen == oxygen.MaxOxygen, "oxygen refill clamps maximum" );
            int deaths = 0; stats.OnDied += () => deaths++; stats.TakeDamageIgnoreInvincible( float.MaxValue ); stats.TakeDamageIgnoreInvincible( 1 );
            Check( stats.IsDead && deaths == 1, "fatal damage invokes death once" );
            var baseline = new PDungeonInfo();
            Check( baseline.IsDifferent( new PDungeonInfo { Speed = baseline.Speed + 1 } ), "PDungeonInfo save detects speed change" );
            Check( baseline.IsDifferent( new PDungeonInfo { Oxygen = baseline.Oxygen + 1 } ), "PDungeonInfo save detects oxygen change" );
            Check( baseline.IsDifferent( new PDungeonInfo { HPRegen = baseline.HPRegen + 1 } ), "PDungeonInfo save detects regen change" );
        } );
        Case( "Customer creation and inventory conservation", () =>
        {
            var standManager = new GameObject( "QA StandManager" ).AddComponent<StandManager>();
            var shelf = new GameObject( "QA Empty shelf" ).AddComponent<StorageStand>(); shelf.enabled = false;
            Set( shelf, "displayStandData", new DisplayStandData { sellingitem = 20001, standId = 3001 } );
            Set( shelf, "standID", 3001 ); shelf.enabled = true; standManager.Register( shelf );
            var customerObject = new GameObject( "QA Customer template" );
            var inventory = customerObject.AddComponent<Inventory>(); inventory.SetCarryCapacity( 1, 1 );
            var customer = customerObject.AddComponent<CustomerNPC>(); customer.enabled = false;
            var spawner = new GameObject( "QA CustomerSpawner" ).AddComponent<CustomerSpawner>(); spawner.enabled = false;
            var container = new GameObject( "QA Customers" ).transform;
            var checkout = new GameObject( "QA Customer checkout" ).AddComponent<CheckoutStand>();
            var exit = new GameObject( "QA Exit" ).transform;
            Set( spawner, "customerPrefab", customer ); Set( spawner, "checkoutStand", checkout ); Set( spawner, "exitPoint", exit ); Set( spawner, "customersContainer", container );
            Call( spawner, "SpawnCustomer" );
            var spawned = container.GetChild( 0 ).gameObject;
            Check( spawned.GetComponent<Inventory>().CountOf( "20001" ) == 0, "new customer must not own uncollected shelf stock" );
            int alive = ( int ) Get( spawner, "aliveCount" ); UnityEngine.Object.DestroyImmediate( spawned );
            Check( ( int ) Get( spawner, "aliveCount" ) == alive - 1, "customer destruction releases spawn capacity" );
        } );
        report.Add( "REFERENCE_RESULTS are recorded separately in references.txt; static counters reset during play reload" );
        report.Add( "RUNTIME_EXCEPTION_COUNT " + runtimeExceptions );
        File.WriteAllLines( DIR + "/logic.txt", report );
        Time.timeScale = 1f;
        EditorApplication.Exit( 0 );
    }
}
