# TownProductionPlayCheck.cs

원본 파일 `Docs/QualityChecks/TownProductionPlayCheck.cs.txt`

원본 SHA256 `19AFB54AFC946F3D3F8321D5047A7D6D0833775ED833AB5C9C98DEEF7DA0577C`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BackEnd;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class TownProductionPlayCheck
{
    const string KEY = "TownProductionPlayCheck";
    const string DIR = "QualityResults/TownProduction";
    static readonly BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly List<string> results = new List<string>();
    static double deadline;
    static int exceptions;
    static int frame;
    static string mode;
    static PlayerInteractStand player;
    static Inventory inventory;
    static CBStandContent stand;
    static object production;
    static StandRecipeData recipe;
    static ItemDataTable output;
    static int inputId;
    static int inputCount;
    static int initialOutput;
    static double initialCollection;
    static Vector3 workPosition;
    static Vector3 awayPosition;

    [Serializable]
    public class Expected
    {
        public int outputId;
        public int inventoryCount;
        public double collection;
        public int quest;
        public int completed;
        public int gold;
    }

    static TownProductionPlayCheck()
    {
        deadline = EditorApplication.timeSinceStartup + 240;
        EditorApplication.update += Tick;
        Application.logMessageReceived += ( message, trace, type ) =>
        {
            if( SessionState.GetBool( KEY, false ) && type == LogType.Exception )
            {
                exceptions++;
                results.Add( "EXCEPTION " + message );
            }
        };
    }

    static T Field<T>( object owner, string name ) => ( T ) owner.GetType().GetField( name, flags ).GetValue( owner );
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, flags ).SetValue( owner, value );
    static bool IsProcessing() => ( bool ) production.GetType().GetProperty( "IsProcessing" ).GetValue( production );
    static void Check( bool value, string label )
    {
        if( value == false )
            throw new Exception( label );
        results.Add( "PASS " + label );
    }

    public static void Run()
    {
        deadline = EditorApplication.timeSinceStartup + 240;
        Directory.CreateDirectory( DIR );
        SessionState.SetBool( KEY, true );
        SessionState.SetInt( KEY + "Phase", 0 );
        SessionState.SetInt( KEY + "Exit", 1 );
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }

    static void Capture( string name )
    {
        Check( SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null && Camera.main != null, "Graphics device and actual scene camera available" );
        var objCamera = new GameObject( "Town production evidence camera" );
        var camera = objCamera.AddComponent<Camera>();
        camera.CopyFrom( Camera.main );
        camera.transform.SetPositionAndRotation( Camera.main.transform.position, Camera.main.transform.rotation );
        var target = RenderTexture.GetTemporary( 1080, 1920, 24 );
        var previousActive = RenderTexture.active;
        var pixels = new Texture2D( 1080, 1920, TextureFormat.RGB24, false );
        try
        {
            var visibleStand = stand != null ? stand : Array.Find( UnityEngine.Object.FindObjectsOfType<CBStandContent>(), value => value.StandId == 1000 );
            if( visibleStand != null )
            {
                var position = visibleStand.transform.position;
                position.z = Camera.main.transform.position.z;
                camera.transform.position = position;
            }
            camera.orthographicSize = 5f;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels( new Rect( 0, 0, 1080, 1920 ), 0, 0 );
            pixels.Apply();
            File.WriteAllBytes( DIR + "/" + name + ".png", pixels.EncodeToPNG() );
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary( target );
            UnityEngine.Object.DestroyImmediate( pixels );
            UnityEngine.Object.DestroyImmediate( objCamera );
        }
    }

    static void MoveTo( Vector3 position )
    {
        player.transform.position = position;
        var body = player.GetComponent<Rigidbody2D>();
        if( body != null )
            body.velocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }

    static void Finish( bool passed )
    {
        File.WriteAllLines( DIR + "/" + mode + ".txt", results );
        SessionState.SetInt( KEY + "Exit", passed ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }

    static void Tick()
    {
        if( SessionState.GetBool( KEY, false ) == false )
            return;
        int phase = SessionState.GetInt( KEY + "Phase", 0 );
        if( phase == 99 && EditorApplication.isPlaying == false )
        {
            SessionState.SetBool( KEY, false );
            EditorApplication.Exit( SessionState.GetInt( KEY + "Exit", 1 ) );
            return;
        }
        if( EditorApplication.isPlaying == false || EditorApplication.isCompiling )
            return;
        try
        {
            if( EditorApplication.isPaused )
                EditorApplication.isPaused = false;
            mode = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_MODE" );
            if( EditorApplication.timeSinceStartup > deadline )
                throw new Exception( "Town production timed out in phase " + phase );
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || Field<bool>( login, "isInitDone" ) == false )
                    return;
                string id = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_ID" );
                Check( id != null && id.StartsWith( "qaq", StringComparison.Ordinal ), "Dedicated account; no guest login or credential reset" );
                var auth = Backend.BMember.CustomLogin( id, Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_PASSWORD" ) );
                Check( auth != null && auth.IsSuccess(), "Dedicated account login succeeds" );
                typeof( BackendManager ).GetMethod( "LoginGetUserInfo", flags ).Invoke( BackendManager.Ins, null );
                SessionState.SetInt( KEY + "Phase", 1 );
                return;
            }
            if( phase == 1 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" || BackendManager.Ins.IsGameDataReady == false || BackendManager.Ins.IsSaving )
                    return;
                if( frame == 0 )
                {
                    frame = Time.frameCount;
                    return;
                }
                if( Time.frameCount < frame + 5 )
                    return;
                player = UnityEngine.Object.FindObjectOfType<PlayerInteractStand>();
                if( player == null )
                    return;
                inventory = Field<Inventory>( player, "inventory" );
                Check( inventory != null, "Actual town player carry inventory initialized" );
                Time.timeScale = 0;
                Set( UserManager.Ins, "applicationPaused", true );
                if( mode == "TownVerify" )
                {
                    var expected = JsonUtility.FromJson<Expected>( File.ReadAllText( DIR + "/expected.json" ) );
                    var item = JsonManager.Ins.GetJson<ItemDataTable>().Find( value => value.itemId == expected.outputId );
                    Check( inventory.CountOf( expected.outputId.ToString() ) == expected.inventoryCount, "Fresh process restores carried production output" );
                    Check( UserManager.Ins.GetCollectedCount( ECollectionType.Ingredient, item.itemType2, item.itemId ) == expected.collection, "Fresh process restores exact production collection without duplicate credit" );
                    var user = UserManager.Ins.userInfo;
                    Check( user.MainQuestID == expected.quest && user.LastCompletedQuestID == expected.completed && user.gold == expected.gold, "Fresh process preserves quest and reward alongside town inventory" );
                    Capture( "reconnected" );
                    frame = Time.frameCount;
                    SessionState.SetInt( KEY + "Phase", 8 );
                    return;
                }
                stand = Array.Find( UnityEngine.Object.FindObjectsOfType<CBStandContent>(), value => value.StandId == 1000 );
                Check( stand != null && UserManager.Ins.IsStandUnlocked( stand.StandId ), "Actual unlocked first processing stand exists" );
                production = Field<object>( stand, "production" );
                recipe = Field<StandRecipeData>( stand, "standRecipeData" );
                var inputs = Field<List<StandRecipeInputData>>( stand, "recipeInputDatas" );
                Check( production != null && recipe != null && inputs.Count == 1 && inputs[ 0 ].inputCount > 0, "Actual chart recipe and runtime production are ready" );
                Check( IsProcessing() == false && Field<int>( production, "OutputCount" ) == 0, "Stand begins without another unfinished or finished batch" );
                foreach( var entry in Field<Dictionary<string, int>>( production, "Inputs" ) )
                    Check( entry.Value == 0, "Stand has no prior buffered material" );
                inputId = inputs[ 0 ].inputItemId1;
                inputCount = inputs[ 0 ].inputCount;
                output = JsonManager.Ins.GetJson<ItemDataTable>().Find( value => value.itemId == recipe.outputItemId );
                Check( output != null && inventory.CountOf( inputId.ToString() ) == 0, "Output chart exists and no extra carried raw material is present" );
                initialOutput = inventory.CountOf( output.itemId.ToString() );
                initialCollection = UserManager.Ins.GetCollectedCount( ECollectionType.Ingredient, output.itemType2, output.itemId );
                Check( inventory.TryAdd( inputId.ToString(), inputCount ), "Controlled setup supplies exactly one raw-material batch to actual carry inventory" );
                results.Add( "CONTROLLED_SETUP Raw material supplied and player position controlled; no production Advance, stand Interact or finished-item grant is called by test." );
                var nearest = typeof( PlayerInteractStand ).GetMethod( "FindNearestTargetStand", flags );
                bool found = false;
                foreach( var collider in stand.GetComponentsInChildren<Collider2D>() )
                {
                    for( int y = -2; y <= 2 && found == false; y++ )
                    {
                        for( int x = -2; x <= 2; x++ )
                        {
                            MoveTo( collider.bounds.center + new Vector3( x * 0.5f, y * 0.5f, 0 ) );
                            if( ( nearest.Invoke( player, null ) as CBStandContent ) != stand )
                                continue;
                            workPosition = player.transform.position;
                            found = true;
                            break;
                        }
                    }
                    if( found )
                        break;
                }
                Check( found, "Existing physics proximity selection targets actual processing stand" );
                awayPosition = workPosition + Vector3.down * 5f;
                Capture( "before-production" );
                Set( UserManager.Ins, "applicationPaused", false );
                Time.timeScale = 1;
                frame = Time.frameCount;
                SessionState.SetInt( KEY + "Phase", 2 );
                return;
            }
            if( phase == 2 )
            {
                if( IsProcessing() == false )
                    return;
                Check( inventory.CountOf( inputId.ToString() ) == 0, "PlayerInteractStand Update deposited the raw batch through normal proximity interaction" );
                Check( UserManager.Ins.GetCollectedCount( ECollectionType.Ingredient, output.itemType2, output.itemId ) == initialCollection, "Starting production grants no early collection credit" );
                Capture( "processing" );
                player.enabled = false;
                MoveTo( awayPosition );
                SessionState.SetInt( KEY + "Phase", 3 );
                return;
            }
            if( phase == 3 )
            {
                if( IsProcessing() )
                    return;
                Check( Field<int>( production, "OutputCount" ) == recipe.outputCount, "Real UserManager Update completes exactly one chart batch without injected elapsed time" );
                Check( UserManager.Ins.GetCollectedCount( ECollectionType.Ingredient, output.itemType2, output.itemId ) == initialCollection + recipe.outputCount, "Actual completion records exact ingredient type and item collection" );
                Capture( "completed" );
                MoveTo( workPosition );
                player.enabled = true;
                SessionState.SetInt( KEY + "Phase", 4 );
                return;
            }
            if( phase == 4 )
            {
                if( inventory.CountOf( output.itemId.ToString() ) == initialOutput )
                    return;
                Check( inventory.CountOf( output.itemId.ToString() ) == initialOutput + recipe.outputCount && Field<int>( production, "OutputCount" ) == 0, "Normal proximity interaction collects exactly one batch into actual carry inventory" );
                Check( inventory.CountOf( inputId.ToString() ) == 0 && IsProcessing() == false, "No raw material or phantom second batch remains" );
                var user = UserManager.Ins.userInfo;
                var expected = new Expected { outputId = output.itemId, inventoryCount = inventory.CountOf( output.itemId.ToString() ), collection = initialCollection + recipe.outputCount, quest = user.MainQuestID, completed = user.LastCompletedQuestID, gold = user.gold };
                File.WriteAllText( DIR + "/expected.json", JsonUtility.ToJson( expected ) );
                BackendManager.Ins.SaveData();
                Capture( "collected" );
                frame = Time.frameCount;
                SessionState.SetInt( KEY + "Phase", 8 );
                return;
            }
            if( phase == 8 && Time.frameCount > frame + 10 && BackendManager.Ins.IsSaving == false )
            {
                Check( exceptions == 0, "No runtime exception during town production or reconnect" );
                Check( File.Exists( DIR + "/" + ( mode == "TownVerify" ? "reconnected" : "collected" ) + ".png" ), "Runtime scene camera render was written; separate from physical screen capture" );
                Check( SceneManager.GetActiveScene().name == "TownScene_Stage1", "Entire test remains in town; no dungeon scene entered" );
                Finish( true );
            }
        }
        catch( Exception exception )
        {
            results.Add( "FAIL " + exception.Message );
            Finish( false );
        }
    }
}

```
