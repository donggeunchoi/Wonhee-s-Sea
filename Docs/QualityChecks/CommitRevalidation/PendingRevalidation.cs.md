# PendingRevalidation.cs

원본 파일 `Docs/QualityChecks/CommitRevalidation/PendingRevalidation.cs.txt`

원본 SHA256 `6ECB2FC31082BFC475AD0321446C21C521A3CE45C9A71F91CB4E8AB2C0D77B7D`

```csharp
using System;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PendingRevalidation
{
    const string KEY = "PendingRevalidation";
    const string LOG = "QualityResults/pending-revalidation.txt";
    static double deadline;
    static int phase;
    static readonly BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Get( object owner, string name ) => owner.GetType().GetField( name, flags ).GetValue( owner );
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, flags ).SetValue( owner, value );
    static object Call( object owner, string name ) => owner.GetType().GetMethod( name, flags ).Invoke( owner, null );
    static PuserInfo Copy( PuserInfo value ) => JsonConvert.DeserializeObject<PuserInfo>( JsonConvert.SerializeObject( value ) );
    static object Persist( object backend )
    {
        object[] args = { null };
        if( !( bool ) backend.GetType().GetMethod( "TryPersistPendingSave", flags ).Invoke( backend, args ) ) throw new Exception( "Persist failed" );
        return args[ 0 ];
    }
    static PendingRevalidation() { deadline = EditorApplication.timeSinceStartup + 180; EditorApplication.update += Tick; }
    public static void Run()
    {
        Directory.CreateDirectory( "QualityResults" );
        File.WriteAllText( LOG, "Committed journal implementation; dedicated account; actual disk files\n" );
        SessionState.SetBool( KEY, true );
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if( !SessionState.GetBool( KEY, false ) || EditorApplication.isCompiling || !EditorApplication.isPlaying ) return;
        try
        {
            if( EditorApplication.timeSinceStartup > deadline ) throw new Exception( "Timeout" );
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || !( bool ) Get( login, "isInitDone" ) ) return;
                RevalidationAuth.Login();
                phase = 1;
                return;
            }
            var backend = BackendManager.Ins;
            if( !backend.IsGameDataReady || backend.IsSaving ) return;
            Time.timeScale = 0;
            Set( UserManager.Ins, "applicationPaused", true );
            PendingSaveEdgeChecks.RunChecks();
            CheckRetryChain();
            File.AppendAllText( LOG, "PASS retry preserves all possible server checkpoints\n" );
            SessionState.SetBool( KEY, false );
            EditorApplication.Exit( 0 );
        }
        catch( Exception e )
        {
            File.AppendAllText( LOG, "FAIL " + e.Message + "\n" );
            SessionState.SetBool( KEY, false );
            EditorApplication.Exit( 1 );
        }
    }
    static void CheckRetryChain()
    {
        var backend = BackendManager.Ins;
        var user = UserManager.Ins;
        object saved = Get( backend, "userInfo" );
        var original = user.userInfo;
        string path = ( string ) Call( backend, "GetPendingSavePath" );
        try
        {
            Set( backend, "<IsBackendLoggedIn>k__BackingField", false );
            user.userInfo = Copy( original );
            user.userInfo.gold += 10;
            var firstTarget = Copy( user.userInfo );
            Set( backend, "pendingSaveInProgress", Persist( backend ) );
            user.userInfo.gold += 10;
            Set( backend, "pendingSaveInProgress", Persist( backend ) );
            Persist( backend );
            Set( backend, "userInfo", firstTarget );
            bool restored = ( bool ) Call( backend, "TryRestorePendingSave" );
            if( !restored ) throw new Exception( "Retry B after lost acknowledgment of A forgets server checkpoint A; valid recovery rejected" );
        }
        finally
        {
            user.userInfo = original;
            Set( backend, "userInfo", saved );
            Set( backend, "pendingSaveInProgress", null );
            Set( backend, "saveRequested", false );
            Set( backend, "<LastSaveError>k__BackingField", "" );
            Set( backend, "<IsBackendLoggedIn>k__BackingField", true );
            if( File.Exists( path ) ) File.Delete( path );
        }
    }
}

```
