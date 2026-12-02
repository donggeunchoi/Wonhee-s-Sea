# QuestServerPlayCheck.cs

원본 파일 `Docs/QualityChecks/QuestServerPlayCheck.cs.txt`

원본 SHA256 `C2E205181D560B6E9B1FA9AC2B4D1AAED0A29EFAD875F94DE841EACFBBF240B1`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BackEnd;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class QuestServerPlayCheck
{
    const string KEY = "QuestServerPlayCheck";
    const string DIR = "QualityResults/QuestServer";
    static double deadline;
    static int frame;
    static int exceptions;
    static string mode;
    static readonly List<string> results = new List<string>();

    [Serializable]
    public class Expected
    {
        public int quest;
        public int completed;
        public int gold;
        public double baseline;
    }

    static QuestServerPlayCheck()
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

    public static void Run()
    {
        Directory.CreateDirectory( DIR );
        SessionState.SetBool( KEY, true );
        SessionState.SetInt( KEY + "Phase", 0 );
        SessionState.SetInt( KEY + "Exit", 1 );
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }

    static object Call( object owner, string name, params object[] args ) => owner.GetType().GetMethod( name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ).Invoke( owner, args );
    static T Field<T>( object owner, string name ) => ( T ) owner.GetType().GetField( name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ).GetValue( owner );
    static void Check( bool value, string message )
    {
        if( value == false )
            throw new Exception( message );
        results.Add( "PASS " + message );
    }
    static Expected State()
    {
        var user = UserManager.Ins.userInfo;
        return new Expected { quest = user.MainQuestID, completed = user.LastCompletedQuestID, gold = user.gold, baseline = user.MainQuestBaseline };
    }
    static void Match( Expected expected, string label )
    {
        var current = State();
        Check( current.quest == expected.quest && current.completed == expected.completed && current.gold == expected.gold && current.baseline == expected.baseline, label );
    }
    static void Save()
    {
        File.WriteAllText( DIR + "/expected.json", JsonUtility.ToJson( State() ) );
        BackendManager.Ins.SaveData();
        SessionState.SetInt( KEY + "Phase", 80 );
        frame = Time.frameCount;
    }
    static void Finish( bool success )
    {
        File.WriteAllLines( DIR + "/" + mode + ".txt", results );
        SessionState.SetInt( KEY + "Exit", success ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }

    static void KillTestProcess()
    {
        Check( exceptions == 0, "No runtime exception before planned shutdown" );
        results.Add( "PLANNED abrupt termination of this isolated Unity process" );
        File.WriteAllLines( DIR + "/" + mode + ".txt", results );
        System.Diagnostics.Process.GetCurrentProcess().Kill();
    }

    static void ClickReturn( DungeonManager dungeon )
    {
        foreach( var button in UnityEngine.Object.FindObjectsOfType<Button>() )
        {
            for( int i = 0; i < button.onClick.GetPersistentEventCount(); i++ )
            {
                if( button.onClick.GetPersistentTarget( i ) != dungeon || button.onClick.GetPersistentMethodName( i ) != "ReturnToTown" )
                    continue;

                Check( button.IsInteractable() && EventSystem.current != null, "Actual result return button and EventSystem are available" );
                var pointer = new PointerEventData( EventSystem.current ) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute( button.gameObject, pointer, ExecuteEvents.pointerClickHandler );
                return;
            }
        }
        throw new Exception( "Actual result return button binding is missing" );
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
            mode = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_MODE" ) ?? "Seed";
            if( EditorApplication.timeSinceStartup > deadline )
                throw new Exception( "Quest test timed out in phase " + phase );
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || Field<bool>( login, "isInitDone" ) == false )
                    return;
                string id = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_ID" );
                string password = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_PASSWORD" );
                Check( !string.IsNullOrEmpty( id ) && id.StartsWith( "qaq", StringComparison.Ordinal ), "Dedicated quest account; guest login never called" );
                var auth = Backend.BMember.CustomLogin( id, password );
                Check( auth != null && auth.IsSuccess(), "Dedicated quest account authentication" );
                Call( BackendManager.Ins, "LoginGetUserInfo" );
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
                Time.timeScale = 0;
                typeof( UserManager ).GetField( "applicationPaused", BindingFlags.Instance | BindingFlags.NonPublic ).SetValue( UserManager.Ins, true );
                if( mode == "Seed" )
                {
                    Check( State().quest == 1 && State().completed == 0, "Fresh account begins quest 1" );
                    Save();
                    return;
                }
                var expected = JsonUtility.FromJson<Expected>( File.ReadAllText( DIR + "/expected.json" ) );
                if( mode == "SettlementLocked" || mode == "SettlementKill" )
                {
                    Match( expected, "Settlement test begins from acknowledged dedicated account" );
                    SessionState.SetInt( KEY + "FishBefore", ( int ) UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) );
                    UserManager.Ins.userInfo.fishContainer.TryGetValue( "D10000", out int storedFish );
                    SessionState.SetInt( KEY + "StoredBefore", storedFish );
                    SessionState.SetInt( KEY + "Phase", 40 );
                    SceneManager.LoadScene( "Gwang_DungeonScene" );
                    frame = Time.frameCount;
                    return;
                }
                if( mode == "VerifySettlement" )
                {
                    Match( expected, "Settlement checkpoint restores quest and reward after actual process termination" );
                    int submittedFish = int.Parse( File.ReadAllText( DIR + "/settlement-count.txt" ) );
                    Check( UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) == submittedFish, "Settlement fish collection survives pending-save process kill" );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Match( expected, "Settlement recovery does not issue reward twice" );
                    Check( File.Exists( ( string ) Call( BackendManager.Ins, "GetPendingSavePath" ) ) == false, "Settlement recovery is acknowledged and journal cleared" );
                    Check( exceptions == 0, "Settlement reconnect has no runtime exception" );
                    Finish( true );
                    return;
                }
                if( mode == "KillLatest" )
                {
                    Match( expected, "Fresh crash test begins from acknowledged server state" );
                    UserManager.Ins.AddGold( 1 );
                    Check( State().gold == expected.gold + 1, "Latest mutation accepted through existing UserManager" );
                    File.WriteAllText( DIR + "/pending-after.json", JsonUtility.ToJson( State() ) );
                    BackendManager.Ins.SaveData();
                    Check( BackendManager.Ins.IsSaving, "Latest mutation save is in flight before actual process kill" );
                    Check( File.Exists( ( string ) Call( BackendManager.Ins, "GetPendingSavePath" ) ), "Recovery journal exists before process termination" );
                    KillTestProcess();
                    return;
                }
                if( mode == "VerifyLatest" )
                {
                    var submitted = JsonUtility.FromJson<Expected>( File.ReadAllText( DIR + "/pending-after.json" ) );
                    Match( submitted, "New process must recover latest submitted mutation; old acknowledged state fails" );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Match( submitted, "Recovery does not duplicate quest reward" );
                    Check( File.Exists( ( string ) Call( BackendManager.Ins, "GetPendingSavePath" ) ) == false, "Recovered save is acknowledged and journal removed" );
                    Check( exceptions == 0, "Latest crash recovery has no runtime exception" );
                    File.WriteAllText( DIR + "/expected.json", JsonUtility.ToJson( State() ) );
                    Finish( true );
                    return;
                }
                if( mode == "VerifyQueued" || mode == "VerifyEquipment" )
                {
                    var submitted = JsonUtility.FromJson<Expected>( File.ReadAllText( DIR + "/pending-after.json" ) );
                    Match( submitted, "Abrupt shutdown restores exactly the latest submitted state including all queued mutations" );
                    if( mode == "VerifyQueued" )
                        Check( State().quest == 7 && State().completed == 6 && State().gold == 507 && UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10001 ) == 1, "First in-flight reward and newer queued seven-gold change both persist" );
                    else
                        Check( State().quest == 8 && State().completed == 7 && State().gold == 507 && UserManager.Ins.equipInfo.TryGetWeaponLevel( 50000, out int level ) && level == 0, "Weapon ownership and quest completion recover together without substituting chart gold reward" );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Match( submitted, "Another completion check never reissues restored gold or equipment reward" );
                    Check( File.Exists( ( string ) Call( BackendManager.Ins, "GetPendingSavePath" ) ) == false, "Recovered multi-table or queued snapshot acknowledged and journal cleared" );
                    File.WriteAllText( DIR + "/expected.json", JsonUtility.ToJson( State() ) );
                    Check( exceptions == 0, "Queued and equipment recovery have no runtime exception" );
                    results.Add( "State " + JsonUtility.ToJson( State() ) );
                    Finish( true );
                    return;
                }
                if( mode == "VerifyPending" )
                {
                    var after = JsonUtility.FromJson<Expected>( File.ReadAllText( DIR + "/pending-after.json" ) );
                    var current = State();
                    bool afterSaved = current.quest == after.quest && current.completed == after.completed && current.gold == after.gold && current.baseline == after.baseline;
                    Check( afterSaved, "Abrupt in-flight termination must restore the latest submitted quest and reward; previous state is a failure" );
                    double collected = UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 );
                    Check( collected == 10, "Final fish collection and quest reward both survive in-flight shutdown" );
                    results.Add( "OBSERVED Latest submitted quest, fish and reward survived process termination." );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Match( current, "Post-crash completion check never duplicates reward" );
                    File.WriteAllText( DIR + "/expected.json", JsonUtility.ToJson( current ) );
                    Finish( true );
                    return;
                }
                Match( expected, "New Unity process restores quest IDs gold and noncumulative baseline" );
                Call( UserManager.Ins, "AdvanceMainQuest", false );
                Match( expected, "Repeated completion check grants no duplicate reward" );
                if( mode == "KillQueued" || mode == "KillEquipment" )
                {
                    if( mode == "KillQueued" )
                    {
                        Check( State().quest == 6 && State().gold == 400, "Queued scenario starts from durable recovered state" );
                        Check( UserManager.Ins.AddDungeonFish( 10001, 1 ), "Actual next quest fish grant accepted" );
                        Call( UserManager.Ins, "AdvanceMainQuest", false );
                        Check( State().quest == 7 && State().gold == 500, "First pending transaction contains quest reward" );
                        BackendManager.Ins.SaveData();
                        Check( BackendManager.Ins.IsSaving, "First transaction still in flight" );
                        string path = ( string ) Call( BackendManager.Ins, "GetPendingSavePath" );
                        string firstJournal = File.ReadAllText( path );
                        UserManager.Ins.AddGold( 7 );
                        BackendManager.Ins.SaveData();
                        Check( File.ReadAllText( path ) != firstJournal && State().gold == 507, "Mutation queued behind in-flight save is journaled before process termination" );
                    }
                    else
                    {
                        Check( State().quest == 7 && State().gold == 507, "Equipment scenario starts after queued recovery" );
                        Check( JsonManager.Ins.GetJson<ItemDataTable>().Exists( item => item.itemId == 50000 && item.itemType1 == ( int ) EItemType.Weapon ), "Injected equipment reward references an actual chart weapon" );
                        var quest = ( QuestData ) typeof( UserManager ).GetProperty( "ActiveMainQuest", BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( UserManager.Ins );
                        quest.RewardType1 = ( int ) EItemType.Weapon;
                        quest.RewardType2 = 50000;
                        quest.RewardCount = 1;
                        results.Add( "CONTROLLED_TEST Only in-memory quest 7 reward changed to weapon; deployed chart unchanged." );
                        Check( UserManager.Ins.AddDungeonFish( 10001, 3 ), "Actual fish grant meets noncumulative equipment test quest" );
                        Call( UserManager.Ins, "AdvanceMainQuest", false );
                        Check( State().quest == 8 && State().completed == 7 && State().gold == 507 && UserManager.Ins.equipInfo.TryGetWeaponLevel( 50000, out int level ) && level == 0, "Actual quest grant records weapon and completion before save" );
                        BackendManager.Ins.SaveData();
                        Check( BackendManager.Ins.IsSaving, "User and equipment transaction pending before termination" );
                    }
                    File.WriteAllText( DIR + "/pending-after.json", JsonUtility.ToJson( State() ) );
                    KillTestProcess();
                    return;
                }
                if( mode == "VerifyDurable" || mode == "Edges" || mode == "VerifyComplete" || mode == "EdgesFinal" || mode == "RetryEdges" )
                {
                    if( mode == "VerifyComplete" || mode == "EdgesFinal" )
                        Check( State().quest == 8 && State().completed == 7 && State().gold == 507 && State().baseline == 4 && UserManager.Ins.equipInfo.TryGetWeaponLevel( 50000, out int level ) && level == 0, "Latest main-code login preserves recovered fish, queued gold, weapon and quest baseline together" );
                    else if( mode != "RetryEdges" )
                        Check( State().quest == 6 && State().completed == 5 && State().gold == 400 && UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) == 10, "Recovered final fish and 100-gold completion reward remain durable on another process login" );
                    string path = ( string ) Call( BackendManager.Ins, "GetPendingSavePath" );
                    Check( File.Exists( path ) == false, "Server acknowledgment removes durable journal after recovery" );
                    if( mode == "Edges" || mode == "EdgesFinal" || mode == "RetryEdges" )
                        results.AddRange( PendingSaveEdgeChecks.RunChecks() );
                    Check( exceptions == 0, "Durable recovery and edge tests have no runtime exception" );
                    results.Add( "State " + JsonUtility.ToJson( State() ) );
                    Finish( true );
                    return;
                }
                if( mode == "Boundary" )
                {
                    Check( State().quest == 5 && UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) == 1, "Noncumulative fish quest starts from actual prior catch baseline" );
                    Check( UserManager.Ins.AddDungeonFish( 10000, 8 ), "Prepare eight actual fish grants before nine-fish quest boundary" );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Check( State().quest == 5 && State().gold == expected.gold && UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) - State().baseline == 8, "One remaining fish does not grant early reward" );
                    Save();
                    return;
                }
                if( mode == "KillBefore" || mode == "KillSaved" )
                {
                    Check( BackendManager.Ins.IsSaving == false, "Last save acknowledged before abrupt shutdown" );
                    KillTestProcess();
                    return;
                }
                if( mode == "VerifyBefore" || mode == "VerifySaved" )
                {
                    Check( exceptions == 0, "Forced shutdown reconnect has no runtime exception" );
                    results.Add( "State " + JsonUtility.ToJson( State() ) );
                    Finish( true );
                    return;
                }
                if( mode == "KillPending" )
                {
                    Check( State().quest == 5 && UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) - State().baseline == 8, "Stored precompletion state restored before pending-save test" );
                    Check( UserManager.Ins.AddDungeonFish( 10000, 1 ), "Final fish accepted through actual grant method" );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Check( State().quest == 6 && State().completed == 5 && State().gold == expected.gold + 100, "Completion changes quest and exactly one reward before save" );
                    File.WriteAllText( DIR + "/pending-after.json", JsonUtility.ToJson( State() ) );
                    BackendManager.Ins.SaveData();
                    Check( BackendManager.Ins.IsSaving, "Save request is pending at abrupt process termination" );
                    KillTestProcess();
                    return;
                }
                if( mode == "Entry" || mode == "Return" )
                {
                    SessionState.SetInt( KEY + "Gold", State().gold );
                    SessionState.SetInt( KEY + "Phase", mode == "Entry" ? 10 : 20 );
                    SceneManager.LoadScene( "Gwang_DungeonScene" );
                    frame = Time.frameCount;
                    return;
                }
                if( mode == "Unlock" )
                {
                    foreach( var standUI in UnityEngine.Object.FindObjectsOfType<StandLockUI>() )
                    {
                        var stand = Field<StandData>( standUI, "stand" );
                        if( stand == null || stand.standId != 1000 )
                            continue;
                        int before = State().gold;
                        Check( before >= stand.cost, "Quest rewards provide actual facility unlock cost" );
                        Field<Button>( standUI, "button" ).onClick.Invoke();
                        Check( State().quest == 4 && State().completed == 3 && State().gold == before - stand.cost + 100, "Actual facility unlock button consumes cost and grants quest 3 reward once" );
                        Save();
                        return;
                    }
                    throw new Exception( "Locked facility 1000 button unavailable" );
                }
                if( mode == "Ingredient" )
                {
                    int before = State().gold;
                    Check( UserManager.Ins.AddItem( EItemType.Ingredient, 20000, 1 ), "Actual ingredient grant accepted; acquisition input is controlled test setup" );
                    Call( UserManager.Ins, "AdvanceMainQuest", false );
                    Check( State().quest == 5 && State().completed == 4 && State().gold == before + 100, "Quest 4 ingredient type and ID grant exactly chart reward" );
                    Save();
                    return;
                }
                Check( mode == "Verify" && State().quest == 5 && State().completed == 4, "Final reconnect preserves completed first four quests" );
                Check( exceptions == 0, "No runtime exception during reconnect verification" );
                Finish( true );
                return;
            }
            if( phase == 40 )
            {
                if( SceneManager.GetActiveScene().name != "Gwang_DungeonScene" || Time.frameCount < frame + 5 || BackendManager.Ins.IsSaving )
                    return;

                Time.timeScale = 0;
                var inventory = UnityEngine.Object.FindObjectOfType<PlayerInventory>();
                Check( inventory != null, "Actual dungeon inventory exists for settlement boundary" );
                inventory.AddFish( 10000 );
                Check( inventory.FishList.Count == 1, "Controlled catch enters actual inventory once" );
                var dungeon = UnityEngine.Object.FindObjectOfType<DungeonManager>();
                dungeon.RequestReturn();
                dungeon.RequestReturn();
                Check( Field<List<int>>( dungeon, "_settledFish" ).Count == 1, "Repeated finish input does not duplicate settlement list" );
                if( mode == "SettlementLocked" )
                {
                    string path = ( string ) Call( BackendManager.Ins, "GetPendingSavePath" );
                    using( var locked = new FileStream( path + ".tmp", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None ) )
                    {
                        int ownedBefore = UserManager.Ins.userInfo.fishContainer[ "D10000" ];
                        try
                        {
                            UserManager.Ins.userInfo.fishContainer[ "D10000" ] = int.MaxValue;
                            ClickReturn( dungeon );
                            Check( Field<List<int>>( dungeon, "_settledFish" ).Count == 1, "Rejected capacity-bound fish remains pending instead of being discarded" );
                            Check( UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) == SessionState.GetInt( KEY + "FishBefore", -1 ), "Rejected fish never advances collection or reward" );
                            Check( SceneManager.GetActiveScene().name == "Gwang_DungeonScene", "Rejected fish prevents scene transition" );
                        }
                        finally
                        {
                            UserManager.Ins.userInfo.fishContainer[ "D10000" ] = ownedBefore;
                        }
                        ClickReturn( dungeon );
                        Check( SceneManager.GetActiveScene().name == "Gwang_DungeonScene", "Local checkpoint write failure keeps dungeon result scene" );
                        Check( Field<bool>( dungeon, "_returning" ) == false, "Local checkpoint failure permits another return attempt" );
                        ClickReturn( dungeon );
                        Check( UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) == SessionState.GetInt( KEY + "FishBefore", -1 ) + 1, "Repeated blocked return never grants settled fish twice" );
                    }
                    results.Add( "EXPECTED_ERROR_LOGS 3 and EXPECTED_WARNING_LOGS 1: rejected capacity-bound fish and locked checkpoint writes; temporary boundary model never sent to server" );
                }
                ClickReturn( dungeon );
                dungeon.ReturnToTown();
                Check( UserManager.Ins.GetCollectedCount( ECollectionType.Fish, 10000 ) == SessionState.GetInt( KEY + "FishBefore", -1 ) + 1, "Return input grants collection exactly once" );
                Check( UserManager.Ins.userInfo.fishContainer[ "D10000" ] == SessionState.GetInt( KEY + "StoredBefore", -1 ) + 1, "Return input adds exactly one owned fish" );
                File.WriteAllText( DIR + "/expected.json", JsonUtility.ToJson( State() ) );
                if( mode == "SettlementKill" )
                {
                    Check( BackendManager.Ins.IsSaving, "Settlement save is pending before abrupt process termination" );
                    Check( File.Exists( ( string ) Call( BackendManager.Ins, "GetPendingSavePath" ) ), "Settlement checkpoint exists before process kill" );
                    File.WriteAllText( DIR + "/settlement-count.txt", ( SessionState.GetInt( KEY + "FishBefore", -1 ) + 1 ).ToString() );
                    KillTestProcess();
                    return;
                }
                SessionState.SetInt( KEY + "Phase", 41 );
                frame = Time.frameCount;
                return;
            }
            if( phase == 41 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" || Time.frameCount < frame + 5 || BackendManager.Ins.IsSaving )
                    return;

                Check( File.Exists( ( string ) Call( BackendManager.Ins, "GetPendingSavePath" ) ) == false, "Unlocked retry reaches town and receives server acknowledgment" );
                Check( exceptions == 0, "Settlement file-failure and retry have no runtime exception" );
                Finish( true );
                return;
            }
            if( phase == 10 || phase == 20 )
            {
                if( SceneManager.GetActiveScene().name != "Gwang_DungeonScene" || Time.frameCount < frame + 5 )
                    return;
                Check( State().quest == 2 && State().completed == 1, "Actual dungeon scene entry selects fish quest" );
                if( phase == 10 )
                {
                    Check( State().gold == SessionState.GetInt( KEY + "Gold", -1 ) + 100, "Scene entry grants exactly quest 1 chart reward" );
                    Save();
                    return;
                }
                Check( State().gold == SessionState.GetInt( KEY + "Gold", -1 ), "Reentering dungeon does not repeat quest 1 reward" );
                var inventory = UnityEngine.Object.FindObjectOfType<PlayerInventory>();
                Check( inventory != null, "Actual dungeon player inventory exists" );
                inventory.AddFish( 10000 );
                Check( inventory.FishList.Count == 1, "Controlled catch enters actual dungeon inventory" );
                var dungeon = UnityEngine.Object.FindObjectOfType<DungeonManager>();
                dungeon.RequestReturn();
                dungeon.ReturnToTown();
                SessionState.SetInt( KEY + "Phase", 30 );
                frame = Time.frameCount;
                return;
            }
            if( phase == 30 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" || Time.frameCount < frame + 5 )
                    return;
                Time.timeScale = 0;
                Check( State().quest == 3 && State().completed == 2 && State().gold == SessionState.GetInt( KEY + "Gold", -1 ) + 100, "Actual dungeon settlement advances quest 2 and grants chart gold once" );
                Save();
                return;
            }
            if( phase == 80 && Time.frameCount > frame + 5 && BackendManager.Ins.IsSaving == false )
            {
                Check( exceptions == 0, "No runtime exception during quest action and save" );
                results.Add( "State " + JsonUtility.ToJson( State() ) );
                results.Add( "NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering." );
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
