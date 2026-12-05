# PMProductionSaveChecks.cs

원본 파일 `Docs/QualityChecks/PMProductionSaveChecks.cs.txt`

원본 SHA256 `7AA5F8E4DB29826BF8C5B29986B24E65B9C36F01B70C80A6F2DE630CC2287098`

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BackEnd;
using LitJson;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PMProductionSaveChecks
{
    const string KEY = "PMProductionSave";
    const string DIR = "QualityResults/Production";
    static readonly List<string> results = new List<string>();
    static double deadline;
    static string mode;
    static string originalGuestHash;
    static bool testAccountConfirmed;
    static int nextPhase;
    static int frame;
    static PMProductionState expected;
    static PMProductionState prior;
    static string priorAck;
    static int exceptions;

    static PMProductionSaveChecks()
    {
        deadline = EditorApplication.timeSinceStartup + 360;
        EditorApplication.update += Tick;
        Application.logMessageReceived += ( message, trace, type ) => { if( SessionState.GetBool( KEY, false ) && type == LogType.Exception ) { exceptions++; results.Add( "EXCEPTION " + message ); } };
    }
    public static void Run()
    {
        var console = typeof( EditorApplication ).Assembly.GetType( "UnityEditor.ConsoleWindow" );
        bool wasErrorPause = ( bool ) console.GetMethod( "GetConsoleErrorPause", BindingFlags.Public | BindingFlags.Static ).Invoke( null, null );
        SessionState.SetBool( KEY + "ErrorPause", wasErrorPause );
        console.GetMethod( "SetConsoleErrorPause", BindingFlags.Public | BindingFlags.Static ).Invoke( null, new object[] { false } );
        SessionState.SetBool( KEY, true );
        SessionState.SetInt( KEY + "Phase", 0 );
        SessionState.SetInt( KEY + "Exit", 1 );
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }
    static T Field<T>( object owner, string name ) => ( T ) owner.GetType().GetField( name, BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( owner );
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, BindingFlags.Instance | BindingFlags.NonPublic ).SetValue( owner, value );
    static object Call( object owner, string name, params object[] args ) => owner.GetType().GetMethod( name, BindingFlags.Instance | BindingFlags.NonPublic ).Invoke( owner, args );
    static void Check( bool value, string message ) { if( !value ) throw new Exception( message ); results.Add( "PASS " + message ); Debug.Log( "[PM_PRODUCTION_STEP] " + message ); }
    static string Hash( string value )
    {
        using( var hash = SHA256.Create() ) return BitConverter.ToString( hash.ComputeHash( Encoding.UTF8.GetBytes( value ) ) ).Replace( "-", "" );
    }
    static string IdentityHash()
    {
        var info = Backend.BMember.GetUserInfo();
        Check( info != null && info.IsSuccess(), "SDK user identity available" );
        return Hash( info.GetReturnValuetoJSON()[ "row" ][ "gamerId" ].ToString() );
    }
    static void Match( PMProductionState a, PMProductionState b, string label )
    {
        Check( a.input == b.input && a.output == b.output && a.processing == b.processing && Math.Abs( a.remaining - b.remaining ) < 0.0002f && Math.Abs( a.collected - b.collected ) < 0.0001, label );
    }
    static void Conservation( PMProductionState state )
    {
        Check( state.input % PMProductionRuntime.InputPerCraft == 0 && state.input / PMProductionRuntime.InputPerCraft + state.output + ( state.processing ? 1 : 0 ) == 3, "Three craft units conserved across input work and output" );
        Check( state.collected == state.output, "Production collection equals actual output count" );
    }
    static void SaveExpected( PMProductionState state )
    {
        typeof( EditorApplication ).Assembly.GetType( "UnityEditor.ConsoleWindow" ).GetMethod( "SetConsoleErrorPause", BindingFlags.Public | BindingFlags.Static ).Invoke( null, new object[] { SessionState.GetBool( KEY + "ErrorPause", false ) } );
        Directory.CreateDirectory( DIR );
        File.WriteAllLines( DIR + "/expected.txt", new[] { PMProductionRuntime.StandID.ToString(), state.input.ToString(), state.output.ToString(), state.processing.ToString(), state.remaining.ToString( "R", CultureInfo.InvariantCulture ), state.collected.ToString( "R", CultureInfo.InvariantCulture ) } );
    }
    static PMProductionState ReadExpected()
    {
        var lines = File.ReadAllLines( DIR + "/expected.txt" );
        Check( int.Parse( lines[ 0 ] ) == PMProductionRuntime.StandID, "Same real recipe stand across new process" );
        return new PMProductionState { input = int.Parse( lines[ 1 ] ), output = int.Parse( lines[ 2 ] ), processing = bool.Parse( lines[ 3 ] ), remaining = float.Parse( lines[ 4 ], CultureInfo.InvariantCulture ), collected = double.Parse( lines[ 5 ], CultureInfo.InvariantCulture ) };
    }
    static PMProductionState ReadServer()
    {
        var building = Backend.GameData.GetMyData( nameof( EGameData.BuildingInfo ), new Where(), 1 );
        var user = Backend.GameData.GetMyData( nameof( EGameData.UserInfo ), new Where(), 1 );
        Check( building != null && building.IsSuccess() && user != null && user.IsSuccess(), "Read production and collection directly from real server" );
        var buildingRow = building.GetFlattenJSON()[ "rows" ][ 0 ];
        var userRow = user.GetFlattenJSON()[ "rows" ][ 0 ];
        var buildingData = ( PBuildingInfo ) Call( BackendManager.Ins, "ReadBuildingInfo", buildingRow.ToJson() );
        var userData = BackEnd.BackndNewtonsoft.Json.JsonConvert.DeserializeObject<PuserInfo>( userRow.ToJson() );
        return PMProductionRuntime.State( buildingData, userData );
    }
    static void SaveAndWait( int phase )
    {
        expected = PMProductionRuntime.State();
        Conservation( expected );
        BackendManager.Ins.SaveData();
        nextPhase = phase;
        SessionState.SetInt( KEY + "Phase", 90 );
    }
    static void Tick()
    {
        if( !SessionState.GetBool( KEY, false ) ) return;
        int phase = SessionState.GetInt( KEY + "Phase", 0 );
        if( phase == 99 && !EditorApplication.isPlaying )
        {
            SessionState.SetBool( KEY, false );
            EditorApplication.Exit( SessionState.GetInt( KEY + "Exit", 1 ) );
            return;
        }
        if( !EditorApplication.isPlaying || EditorApplication.isCompiling ) return;
        try
        {
            if( EditorApplication.isPaused ) EditorApplication.isPaused = false;
            if( EditorApplication.timeSinceStartup > deadline ) throw new Exception( "Production QA timeout phase=" + phase );
            mode = Environment.GetEnvironmentVariable( "WONHEE_PROD_QA_MODE" );
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || !Field<bool>( login, "isInitDone" ) ) return;
                Directory.CreateDirectory( DIR );
                results.Add( "Console ErrorPause before test: " + SessionState.GetBool( KEY + "ErrorPause", false ) );
                if( mode == "Seed" )
                {
                    var guest = Backend.BMember.GuestLogin();
                    Check( guest != null && guest.IsSuccess(), "Existing guest still accessible without deleting local credentials" );
                    originalGuestHash = IdentityHash();
                    File.WriteAllText( DIR + "/original-guest.sha256", originalGuestHash );
                }
                else originalGuestHash = File.ReadAllText( DIR + "/original-guest.sha256" );
                string id = Environment.GetEnvironmentVariable( "WONHEE_PROD_QA_ID" );
                string password = Environment.GetEnvironmentVariable( "WONHEE_PROD_QA_PASSWORD" );
                Check( !string.IsNullOrEmpty( id ) && id.StartsWith( "qap", StringComparison.Ordinal ) && !string.IsNullOrEmpty( password ), "Protected dedicated QA credentials supplied" );
                var auth = Backend.BMember.CustomLogin( id, password );
                if( ( auth == null || !auth.IsSuccess() ) && mode == "Seed" )
                {
                    var signup = Backend.BMember.CustomSignUp( id, password, "Production persistence QA" );
                    Check( signup != null && ( signup.IsSuccess() || signup.GetStatusCode() == "409" ), "Dedicated QA account created or already exists" );
                    auth = Backend.BMember.CustomLogin( id, password );
                }
                Check( auth != null && auth.IsSuccess(), "Dedicated QA custom login succeeded" );
                Check( IdentityHash() != originalGuestHash, "Test writes are isolated from original guest account" );
                testAccountConfirmed = true;
                Call( BackendManager.Ins, "LoginGetUserInfo" );
                SessionState.SetInt( KEY + "Phase", 1 );
                return;
            }
            if( phase == 1 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" || !BackendManager.Ins.IsGameDataReady ) return;
                Time.timeScale = 0;
                Set( UserManager.Ins, "applicationPaused", true );
                if( frame == 0 ) frame = Time.frameCount;
                if( Time.frameCount < frame + 4 || BackendManager.Ins.IsSaving ) return;
                Check( testAccountConfirmed, "Real game data loaded for dedicated test account" );
                if( mode == "Seed" )
                {
                    PMProductionRuntime.Seed();
                    expected = PMProductionRuntime.State();
                    Check( expected.input == PMProductionRuntime.InputPerCraft * 3 && !expected.processing && expected.output == 0, "Real chart input prepared before craft start" );
                    SaveAndWait( 2 );
                    return;
                }
                PMProductionRuntime.Bind();
                expected = ReadExpected();
                Match( PMProductionRuntime.State(), expected, "New process login restored exact input output timer and collection" );
                Conservation( expected );
                Check( !PMProductionRuntime.Advance( 0 ), "Reconnect alone does not complete or duplicate a craft" );
                Match( PMProductionRuntime.State(), expected, "Zero elapsed reconnect preserves all quantities" );
                if( mode == "ReconnectBefore" )
                {
                    Check( expected.processing && expected.remaining > 0.01f, "Mid-craft state available for boundary test" );
                    Check( !PMProductionRuntime.Advance( expected.remaining - 0.01f ), "Advance to just before completion without producing" );
                    SaveAndWait( 30 ); return;
                }
                if( mode == "ReconnectAfter" )
                {
                    Check( PMProductionRuntime.Advance( expected.remaining + 0.01f ), "Restored near-complete craft finishes once" );
                    var state = PMProductionRuntime.State();
                    Check( state.output == expected.output + 1 && state.input == expected.input - PMProductionRuntime.InputPerCraft && state.processing, "Auto continuation reserves next batch once" );
                    SaveAndWait( 30 ); return;
                }
                if( mode == "LostAck" )
                {
                    priorAck = Field<string>( BackendManager.Ins, "savedBuildingInfo" );
                    PMProductionTransport.Requests = 0;
                    Check( PMProductionRuntime.Advance( expected.remaining + 0.01f ), "Next actual batch completes before lost acknowledgment test" );
                    expected = PMProductionRuntime.State(); Conservation( expected );
                    PMProductionTransport.HoldSuccess = true;
                    BackendManager.Ins.SaveData();
                    SessionState.SetInt( KEY + "Phase", 40 ); return;
                }
                if( mode == "Complete" )
                {
                    Check( PMProductionRuntime.Advance( expected.remaining + 0.01f ), "Last actual batch completes" );
                    var state = PMProductionRuntime.State();
                    Check( state.output == 3 && state.input == 0 && !state.processing && state.collected == 3, "All three batches finish with no duplicated material or output" );
                    prior = expected;
                    priorAck = Field<string>( BackendManager.Ins, "savedBuildingInfo" );
                    expected = PMProductionRuntime.State();
                    PMProductionTransport.RejectNext = true;
                    BackendManager.Ins.SaveData();
                    SessionState.SetInt( KEY + "Phase", 5 ); return;
                }
                if( mode == "VerifyFinal" )
                {
                    Check( expected.output == 3 && expected.input == 0 && !expected.processing && expected.collected == 3, "Final completed state survives another new process" );
                    Match( ReadServer(), expected, "Final server quantities and collection match restored completed state" );
                    Finish( true ); return;
                }
                throw new Exception( "Unknown QA mode" );
            }
            if( phase == 90 )
            {
                if( BackendManager.Ins.IsSaving ) return;
                Check( BackendManager.Ins.LastSaveError == string.Empty, "Actual save acknowledgment succeeded" );
                Match( ReadServer(), expected, "Real server matches acknowledged production snapshot" );
                SessionState.SetInt( KEY + "Phase", nextPhase );
                return;
            }
            if( phase == 2 )
            {
                Check( PMProductionRuntime.Start(), "Actual production starts" );
                Check( PMProductionRuntime.State().input == PMProductionRuntime.InputPerCraft * 2, "Start consumes exactly one batch of material" );
                SaveAndWait( 3 ); return;
            }
            if( phase == 3 )
            {
                Check( !PMProductionRuntime.Advance( PMProductionRuntime.Duration * 0.4f ), "Actual production advances partially" );
                SaveAndWait( 4 ); return;
            }
            if( phase == 4 )
            {
                prior = PMProductionRuntime.State();
                priorAck = Field<string>( BackendManager.Ins, "savedBuildingInfo" );
                Check( !PMProductionRuntime.Advance( PMProductionRuntime.Duration * 0.2f ), "Production progresses while last checkpoint remains acknowledged" );
                expected = PMProductionRuntime.State();
                PMProductionTransport.RejectNext = true;
                BackendManager.Ins.SaveData();
                SessionState.SetInt( KEY + "Phase", 5 ); return;
            }
            if( phase == 5 )
            {
                if( BackendManager.Ins.LastSaveError == string.Empty ) return;
                Check( !Field<bool>( BackendManager.Ins, "saveInProgress" ) && BackendManager.Ins.IsSaving, "Real rejected transaction unlocks save and queues retry" );
                Check( Field<string>( BackendManager.Ins, "savedBuildingInfo" ) == priorAck, "Rejected save cannot mark new snapshot acknowledged" );
                Match( ReadServer(), prior, "Rejected transaction leaves prior server state intact" );
                Match( PMProductionRuntime.State(), expected, "Save failure preserves latest in-memory production progress" );
                nextPhase = 30;
                SessionState.SetInt( KEY + "Phase", 90 ); return;
            }
            if( phase == 40 )
            {
                if( PMProductionTransport.Held.Count < 1 ) return;
                Match( ReadServer(), expected, "Server committed real transaction although acknowledgment is withheld" );
                Check( Field<string>( BackendManager.Ins, "savedBuildingInfo" ) == priorAck && BackendManager.Ins.IsSaving, "Withheld acknowledgment does not mark local snapshot saved" );
                Set( BackendManager.Ins, "saveStartedAt", Time.realtimeSinceStartup - 46f );
                SessionState.SetInt( KEY + "Phase", 41 ); return;
            }
            if( phase == 41 )
            {
                if( BackendManager.Ins.LastSaveError == string.Empty ) return;
                Check( !Field<bool>( BackendManager.Ins, "saveInProgress" ) && BackendManager.Ins.IsSaving, "Dropped save acknowledgment times out and queues recovery" );
                SessionState.SetInt( KEY + "Phase", 42 ); return;
            }
            if( phase == 42 )
            {
                if( PMProductionTransport.Held.Count < 2 ) return;
                Check( PMProductionTransport.Requests == 2, "Timeout retries same absolute state once" );
                PMProductionTransport.Held[ 0 ]();
                Check( Field<bool>( BackendManager.Ins, "saveInProgress" ) && Field<string>( BackendManager.Ins, "savedBuildingInfo" ) == priorAck, "Late old acknowledgment cannot unlock or acknowledge new request" );
                PMProductionTransport.Held[ 1 ]();
                PMProductionTransport.HoldSuccess = false;
                Check( !BackendManager.Ins.IsSaving && BackendManager.Ins.LastSaveError == string.Empty, "Current retry acknowledgment completes recovery" );
                Match( ReadServer(), expected, "Repeated absolute transaction does not duplicate materials output or collection" );
                SessionState.SetInt( KEY + "Phase", 30 ); return;
            }
            if( phase == 30 )
            {
                SaveExpected( expected );
                Conservation( expected );
                Check( exceptions == 0, "No runtime exception in production save stage" );
                Finish( true );
            }
        }
        catch( Exception e ) { results.Add( "FAIL " + e ); Finish( false ); }
    }
    static void Finish( bool success )
    {
        if( BackendManager.Ins != null )
        {
            Field<HashSet<EGameData>>( BackendManager.Ins, "loadedGameData" ).Clear();
            BackendManager.Ins.enabled = false;
        }
        if( UserManager.Ins != null ) Set( UserManager.Ins, "applicationPaused", true );
        if( success && testAccountConfirmed )
        {
            var guest = Backend.BMember.GuestLogin();
            if( guest == null || !guest.IsSuccess() || IdentityHash() != originalGuestHash ) { results.Add( "FAIL Original guest authentication restoration" ); success = false; }
            else results.Add( "PASS Original guest account remains accessible and authentication restored" );
        }
        Directory.CreateDirectory( DIR );
        File.WriteAllLines( DIR + "/" + ( mode ?? "unknown" ) + ".txt", results );
        Debug.Log( "[PM_PRODUCTION] " + ( success ? "PASS" : "FAIL" ) + " mode=" + mode + " records=" + results.Count );
        Time.timeScale = 1;
        SessionState.SetInt( KEY + "Exit", success ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }
}

```
