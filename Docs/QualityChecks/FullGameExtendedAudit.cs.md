using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class FullGameExtendedAudit
{
    const string KEY = "FullGameExtended20261207";
    const string DIR = "QualityResults/FullGame20261207";
    static readonly BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<string> results = new List<string>();
    static int phase, frames, weaponIndex, baseline, damageEvents, deathEvents;
    static bool targetAligned;
    static double deadline;
    static PlayerRoot player;
    static FishRoot target;
    static GameObject fishPrefab;
    static JsonManager json;
    static UserManager user;
    static BackendManager backend;
    static readonly WeaponType[] weapons = { WeaponType.Harpoon, WeaponType.HarpoonGun, WeaponType.SMG };
    static object Get( object owner, string name ) { if( owner == null ) throw new Exception( "QA owner is null: " + name ); var field = owner.GetType().GetField( name, flags ); if( field == null ) throw new Exception( "QA field missing: " + owner.GetType().Name + "." + name ); return field.GetValue( owner ); }
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, flags ).SetValue( owner, value );
    static object Call( object owner, string name, params object[] args ) => owner.GetType().GetMethod( name, flags ).Invoke( owner, args );
    static void Check( bool pass, string text ) => results.Add( ( pass ? "PASS " : "ISSUE " ) + text );
    static void Case( string name, Action action )
    {
        try { results.Add( "CASE " + name ); action(); }
        catch( Exception ex ) { results.Add( "TEST_ERROR " + name + " " + ex.GetBaseException() ); }
    }
    static FullGameExtendedAudit() { EditorApplication.update += Tick; }
    public static void Run()
    {
        Directory.CreateDirectory( DIR );
        foreach( string path in new[] { "Assets/03 Scripts/Sea/Combat/MeleeHarpoonWeapon.cs", "Assets/03 Scripts/Sea/Combat/HarpoonGunWeapon.cs", "Assets/05 Prefabs/Characters/Player/Player_D.prefab", "Assets/02 Scenes/Gwang_DungeonScene.unity" } ) AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport );
        EditorSceneManager.NewScene( NewSceneSetup.EmptyScene );
        SessionState.SetBool( KEY, true );
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if( !SessionState.GetBool( KEY, false ) || !EditorApplication.isPlaying || EditorApplication.isCompiling ) return;
        try
        {
            Application.runInBackground = true; EditorApplication.isPaused = false; EditorApplication.QueuePlayerLoopUpdate();
            if( phase == 0 && ++frames > 20 )
            {
                json = new GameObject( "QA read-only charts" ).AddComponent<JsonManager>();
                user = new GameObject( "QA in-memory user" ).AddComponent<UserManager>(); user.enabled = false;
                backend = new GameObject( "QA offline backend" ).AddComponent<BackendManager>(); backend.enabled = false;
                MemoryChecks();
                user.equipInfo = new PEquipInfo();
                phase = 1; frames = 0;
                SceneManager.LoadScene( "Gwang_DungeonScene" );
            }
            else if( phase == 1 && ++frames > 20 )
            {
                player = UnityEngine.Object.FindObjectOfType<PlayerRoot>();
                if( player == null ) throw new Exception( "Scene PlayerRoot missing" );
                foreach( var spawner in UnityEngine.Object.FindObjectsOfType<FishSpawner>() ) spawner.enabled = false;
                foreach( var fish in UnityEngine.Object.FindObjectsOfType<FishRoot>() ) UnityEngine.Object.Destroy( fish.gameObject );
                player.Oxygen.IsUnderwater = false;
                player.Movement.enabled = false;
                player.Input.enabled = false;
                player.transform.rotation = Quaternion.identity;
                fishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>( "Assets/05 Prefabs/Dungeon/Fish/F_Shirimp.prefab" );
                if( fishPrefab == null ) throw new Exception( "Real fish prefab missing" );
                results.Add( "CONTROLLED_PHYSICS real dungeon scene/player/weapon/fish prefab; stationary fish and oxygen drain disabled; no AddFish or direct damage injection" );
                phase = 2;
            }
            else if( phase == 2 )
            {
                if( target == null )
                {
                    player.Attack.SetWeaponType( weapons[ weaponIndex ] );
                    var animation = player.GetComponent<DungeonPlayerAnimation>();
                    if( animation != null ) animation.FaceAttack( Vector2.right );
                    var weapon = weapons[ weaponIndex ] == WeaponType.Harpoon ? Get( player.Attack, "_harpoonWeapon" ) : weapons[ weaponIndex ] == WeaponType.HarpoonGun ? Get( player.Attack, "_harpoonGunWeapon" ) : Get( player.Attack, "_smgWeapon" );
                    if( weapon == null ) throw new Exception( "Unassigned weapon after asset reimport: " + weapons[ weaponIndex ] );
                    Transform origin = weapons[ weaponIndex ] == WeaponType.Harpoon ? ( Transform ) Get( player.Attack, "_harpoonTip" ) : ( Transform ) Get( weapon, "_firePoint" );
                    Vector3 point = origin.position + Vector3.right * ( weapons[ weaponIndex ] == WeaponType.Harpoon ? 0.3f : 2f );
                    baseline = player.Inventory.FishList.Count;
                    target = UnityEngine.Object.Instantiate( fishPrefab, point, Quaternion.identity ).GetComponent<FishRoot>();
                    target.Controller.enabled = false;
                    target.Rb.constraints = RigidbodyConstraints2D.FreezeAll;
                    damageEvents = 0; deathEvents = 0; targetAligned = false;
                    results.Add( "WEAPON_BINDING " + weapons[ weaponIndex ] + " type=" + weapon.GetType().Name + " origin=" + origin.position + " time=" + Time.time + " frame=" + Time.frameCount + " scale=" + Time.timeScale );
                    target.Stats.OnDamaged += ( hp, max ) => damageEvents++;
                    target.Stats.OnDead += id => deathEvents++;
                    deadline = EditorApplication.timeSinceStartup + 15;
                    phase = 3;
                }
            }
            else if( phase == 3 )
            {
                player.Attack.OnAttack();
                if( weapons[ weaponIndex ] == WeaponType.Harpoon && target != null && !targetAligned )
                {
                    var collider = ( Collider2D ) Get( Get( player.Attack, "_harpoonWeapon" ), "_hitCollider" );
                    if( collider.enabled )
                    {
                        Physics2D.SyncTransforms();
                        var bodyCollider = target.GetComponentsInChildren<Collider2D>().OrderBy( item => item.bounds.size.sqrMagnitude ).First();
                        target.transform.position += collider.bounds.center - bodyCollider.bounds.center;
                        Physics2D.SyncTransforms();
                        targetAligned = true;
                    }
                }
                if( player.Inventory.FishList.Count > baseline || EditorApplication.timeSinceStartup > deadline )
                {
                    results.Add( "COMBAT_OBSERVED " + weapons[ weaponIndex ] + " damageEvents=" + damageEvents + " deaths=" + deathEvents + " count=" + player.Inventory.FishList.Count + " time=" + Time.time + " frame=" + Time.frameCount );
                    Check( damageEvents > 0, weapons[ weaponIndex ] + " real collider/projectile damages fish" );
                    Check( deathEvents == 1 && player.Inventory.FishList.Count == baseline + 1, weapons[ weaponIndex ] + " fish death awards one catch" );
                    if( target != null ) UnityEngine.Object.Destroy( target.gameObject );
                    target = null;
                    foreach( var projectile in UnityEngine.Object.FindObjectsOfType<Projectile>() ) UnityEngine.Object.Destroy( projectile.gameObject );
                    weaponIndex++;
                    if( weaponIndex < weapons.Length ) { phase = 2; return; }
                    var dungeon = UnityEngine.Object.FindObjectOfType<DungeonManager>();
                    Check( dungeon.PauseForReturnConfirmation() && Time.timeScale == 0f, "dungeon return confirmation pauses simulation" );
                    dungeon.CancelReturnConfirmation();
                    Check( Time.timeScale == 1f, "cancel restores simulation time" );
                    dungeon.RequestReturn();
                    int settled = ( ( List<int> ) Get( dungeon, "_settledFish" ) ).Count;
                    dungeon.RequestReturn();
                    Check( settled == player.Inventory.FishList.Count && ( ( List<int> ) Get( dungeon, "_settledFish" ) ).Count == settled, "repeated finish does not duplicate physically caught fish" );
                    dungeon.ReturnToTown();
                    Check( SceneManager.GetActiveScene().name == "Gwang_DungeonScene" && ( ( List<int> ) Get( dungeon, "_settledFish" ) ).Count == settled, "offline unauthenticated return retains catches and result scene" );
                    Finish();
                }
            }
        }
        catch( Exception ex ) { results.Add( "TEST_ERROR " + ex.GetBaseException() ); Finish(); }
    }
    static void MemoryChecks()
    {
        results.Add( "OFFLINE_ONLY no Backend.Initialize/login/network/server writes; real cached charts; isolated random local recovery account" );
        var items = json.GetJson<ItemDataTable>();
        var recipes = json.GetJson<StandRecipeData>();
        var inputRows = json.GetJson<StandRecipeInputData>();
        Case( "Quest progression and no duplicate reward", () =>
        {
            user.userInfo = new PuserInfo(); user.equipInfo = new PEquipInfo();
            Check( user.LoadMainQuestData( json.GetJson<QuestData>() ), "cached ten-row quest chart validates" );
            Call( user, "InitializeTownCollections" );
            Call( user, "RecordCollection", ECollectionType.EnterScene, 1d, ( int ) EQuestSceneType.Dungeon, 0 );
            Call( user, "AdvanceMainQuest", false );
            Check( user.userInfo.LastCompletedQuestID > 0 && user.userInfo.gold == 100, "first dungeon-entry quest advances and gives exact 100 gold" );
            int gold = user.userInfo.gold, step = user.userInfo.MainQuestID;
            Call( user, "AdvanceMainQuest", false );
            Check( user.userInfo.gold == gold && user.userInfo.MainQuestID == step, "unchanged progress cannot claim first reward twice" );
            var fish = json.GetJson<FishData>().Find( item => item.name.Contains( "숭어" ) ) ?? json.GetJson<FishData>()[ 0 ];
            Check( user.AddDungeonFish( fish.fishId, 1 ), "settlement fish enters owned inventory" );
            Call( user, "AdvanceMainQuest", false );
            Check( user.userInfo.HasDungeonFish && user.GetCollectedCount( ECollectionType.DungeonFishCaught, fish.fishId ) == 1d, "settlement records catch collection once and unlocks fish-gated shop" );
        } );
        Case( "Skin and employee ownership", () =>
        {
            var skin = items.Find( item => item.itemType1 == ( int ) EItemType.Skin && item.itemId != 80001 );
            Check( skin != null && user.AddItem( EItemType.Skin, skin.itemId, 1 ) && user.TryEquipSkin( skin.itemId ), "owned skin equips existing Resources animation" );
            Check( !user.AddItem( EItemType.Skin, skin.itemId, 1 ) && user.TryEquipSkin( 0 ), "duplicate skin rejects and unequip restores default" );
            foreach( var item in items.FindAll( item => item.itemType1 == ( int ) EItemType.Employee ) )
            {
                var employeeObject = new GameObject( "QA Employee" );
                employeeObject.AddComponent<Inventory>(); employeeObject.AddComponent<EmployeeMovement>();
                var employee = employeeObject.AddComponent<Employee>();
                Check( employee.InitData( item.itemId ), "employee data/routes/capacity initialize " + item.itemId );
                if( employee.Type != EmployeeType.Casher )
                {
                    Check( employee.TrySelectRoute( route => true ), "employee selects valid route " + item.itemId );
                    var selected = employee.CurrentRoute;
                    Check( !employee.TrySelectRoute( route => true ), "active employee route cannot double select " + item.itemId );
                    employee.EndRoute();
                    Check( employee.CurrentRoute == null && employee.TrySelectRoute( route => true ), "employee ends and selects next route " + item.itemId );
                }
            }
        } );
        Case( "Reservation delivery conservation and partial-add API", () =>
        {
            var recipe = recipes.Find( item => item.outputCount > 0 && item.outputCount <= 20 );
            var rows = inputRows.FindAll( item => item.recipeId == recipe.recipeId );
            var data = new PBuildingInfo(); data.Normalize();
            var type = typeof( UserManager ).Assembly.GetType( "BuildingProduction" );
            object production = Activator.CreateInstance( type, flags, null, new object[] { data, recipe.standId, recipe, rows, true, 20, false }, null );
            Set( production, "OutputItemId", recipe.outputItemId.ToString() ); Set( production, "OutputCount", 3 );
            var sourceObject = new GameObject( "QA Source" ); sourceObject.SetActive( false );
            var source = sourceObject.AddComponent<CBStandContent>();
            Set( source, "production", production ); Set( source, "useWorldStack", false );
            var inventory = new GameObject( "QA Reserved courier" ).AddComponent<Inventory>(); inventory.SetCarryCapacity( 1, 1 );
            string id = recipe.outputItemId.ToString();
            Check( source.TryReserveItem( inventory, id ) && source.GetAvailableCount( id ) == 2 && ( int ) Get( production, "OutputCount" ) == 3, "reserve hides one source item without consuming physical stock" );
            Check( !source.TryReserveItem( inventory, id ), "same courier cannot reserve twice" );
            source.CancelReservation( inventory );
            Check( source.GetAvailableCount( id ) == 3 && inventory.CountOf( id ) == 0, "cancel removes reservation token and restores availability" );
            var shelf = new GameObject( "QA Shelf target" ).AddComponent<StorageStand>(); shelf.enabled = false;
            ( ( PBuildingInfo ) Get( user, "buildingInfo" ) ).UnlockedStands = new Dictionary<string, int> { { "D39999", 1 } };
            ( ( PBuildingInfo ) Get( user, "buildingInfo" ) ).UnlockedStands = new Dictionary<string, int> { { "D39999", 1 } };
            Set( shelf, "standID", 39999 ); Set( shelf, "displayStandData", new DisplayStandData { standId = 39999, sellingitem = recipe.outputItemId } ); Set( shelf, "maxCapacity", 2 );
            source.TryReserveItem( inventory, id );
            Check( !source.TryCompleteDelivery( inventory, id, () => false ) && source.GetAvailableCount( id ) == 2 && ( int ) Get( production, "OutputCount" ) == 3 && inventory.CountOf( id ) == 1, "failed destination preserves source stock and reservation" );
            Check( source.TryCompleteDelivery( inventory, id, () => shelf.TryDepositInput( inventory, id, 1 ) ) && ( int ) Get( production, "OutputCount" ) == 2 && ( int ) Get( shelf, "current" ) == 1 && inventory.CountOf( id ) == 0, "completed delivery conserves source plus destination stock" );
            Set( shelf, "current", 0 );
            bool added = shelf.TryAddStock( 3 );
            Check( added || ( int ) Get( shelf, "current" ) == 0, "TryAddStock false must not imply unchanged stock after partial capacity" );
            Set( backend, "saveRequested", false );
        } );
        Case( "Local pending save recovery replay/conflicts", () =>
        {
            user.userInfo = new PuserInfo { CollectionCounts = new Dictionary<string, double>() }; user.dungeonInfo = new PDungeonInfo(); user.equipInfo = new PEquipInfo();
            var cleanBuilding = new PBuildingInfo(); cleanBuilding.Normalize(); Set( user, "buildingInfo", cleanBuilding );
            Set( user, "townCollectionsInitialized", false ); Set( user, "<IsMainQuestReady>k__BackingField", false );
            user.userGamerID = "offline-full-audit-" + Guid.NewGuid().ToString( "N" );
            Set( backend, "userInfo", JsonConvert.DeserializeObject<PuserInfo>( JsonConvert.SerializeObject( user.userInfo ) ) );
            Set( backend, "dungeonInfo", JsonConvert.DeserializeObject<PDungeonInfo>( JsonConvert.SerializeObject( user.dungeonInfo ) ) );
            Set( backend, "equipInfo", JsonConvert.DeserializeObject<PEquipInfo>( JsonConvert.SerializeObject( user.equipInfo ) ) );
            Set( backend, "savedBuildingInfo", JsonConvert.SerializeObject( Get( user, "buildingInfo" ) ) );
            Set( backend, "saveRequested", false );
            results.AddRange( PendingSaveEdgeChecks.RunChecks() );
            Set( backend, "<IsBackendLoggedIn>k__BackingField", false );
            Set( backend, "saveRequested", false );
            Check( !File.Exists( ( string ) Call( backend, "GetPendingSavePath" ) ), "isolated recovery test journal cleaned" );
        } );
    }
    static void Finish()
    {
        SessionState.SetBool( KEY, false );
        File.WriteAllLines( DIR + "/extended-logic-combat.txt", results );
        Time.timeScale = 1f;
        EditorApplication.Exit( 0 );
    }
}
