# PendingSaveEdgeChecks.cs

원본 파일 `Docs/QualityChecks/PendingSaveEdgeChecks.cs.txt`

원본 SHA256 `E19883E1ED85A39CBB5B19E6CA04D5D52E21EDF26D8D5C2EEB34DBCBA16B7C87`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;

public static class PendingSaveEdgeChecks
{
    static readonly BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Call( object owner, string name, params object[] args ) => owner.GetType().GetMethod( name, flags ).Invoke( owner, args );
    static object Get( object owner, string name ) => owner.GetType().GetField( name, flags ).GetValue( owner );
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, flags ).SetValue( owner, value );
    static object Persist( BackendManager backend )
    {
        object[] arguments = { null };
        if( ( bool ) backend.GetType().GetMethod( "TryPersistPendingSave", flags ).Invoke( backend, arguments ) == false )
            throw new Exception( "Journal persistence failed" );
        return arguments[ 0 ];
    }
    static PuserInfo Copy( PuserInfo value ) => JsonConvert.DeserializeObject<PuserInfo>( JsonConvert.SerializeObject( value ) );

    public static List<string> RunChecks()
    {
        var results = new List<string>();
        Action<bool, string> check = ( value, label ) =>
        {
            if( value == false )
                throw new Exception( label );
            results.Add( "PASS " + label );
        };
        var backend = BackendManager.Ins;
        var user = UserManager.Ins;
        string path = ( string ) Call( backend, "GetPendingSavePath" );
        check( File.Exists( path ) == false && backend.IsSaving == false, "Acknowledged recovery journal removed before edge tests" );
        var originalUser = user.userInfo;
        var originalDungeon = user.dungeonInfo;
        object originalBuilding = Get( user, "buildingInfo" );
        var originalEquip = user.equipInfo;
        string originalAccount = user.userGamerID;
        object originalSavedUser = Get( backend, "userInfo" );
        object originalSavedDungeon = Get( backend, "dungeonInfo" );
        object originalSavedEquip = Get( backend, "equipInfo" );
        object originalSavedBuilding = Get( backend, "savedBuildingInfo" );
        object originalRequested = Get( backend, "saveRequested" );
        object originalError = Get( backend, "<LastSaveError>k__BackingField" );
        object originalMigration = Get( backend, "buildingSaveRequiresMigration" );
        try
        {
            // Only in-memory copies and this dedicated account's journal are changed.
            // No server write is allowed during these edge tests.
            Set( backend, "<IsBackendLoggedIn>k__BackingField", false );
            var baseUser = Copy( originalUser );
            Set( backend, "userInfo", Copy( baseUser ) );
            user.userInfo = Copy( baseUser );
            user.userInfo.gold += 10;
            object first = Persist( backend );
            string firstID = ( string ) Get( first, "id" );
            Set( backend, "pendingSaveInProgress", first );
            user.userInfo.gold += 10;
            object latest = Persist( backend );
            string latestID = ( string ) Get( latest, "id" );
            check( firstID != latestID, "Queued mutations receive distinct durable journal IDs" );
            Call( backend, "ClearPendingSave", firstID );
            check( File.Exists( path ) && File.ReadAllText( path ).Contains( latestID ), "Old acknowledgment cannot delete a newer queued journal" );

            var intermediate = Copy( baseUser );
            intermediate.gold += 10;
            Set( backend, "userInfo", intermediate );
            user.userInfo = Copy( intermediate );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ), "Acknowledged intermediate in-flight snapshot permits latest queued recovery" );
            check( user.userInfo.gold == baseUser.gold + 20, "Queued latest state restores exactly once without adding reward again" );
            check( ( ( PuserInfo ) Get( backend, "userInfo" ) ).gold == intermediate.gold, "Recovery retains server baseline so a real transaction is still required" );
            Call( backend, "ClearPendingSave", latestID );
            Set( backend, "pendingSaveInProgress", null );

            // Two unanswered submissions can both have reached the server before another queued edit.
            Set( backend, "userInfo", Copy( baseUser ) );
            user.userInfo = Copy( baseUser );
            user.userInfo.gold += 10;
            object unansweredFirst = Persist( backend );
            Set( backend, "pendingSaveInProgress", unansweredFirst );
            user.userInfo.gold += 10;
            object unansweredRetry = Persist( backend );
            Set( backend, "pendingSaveInProgress", unansweredRetry );
            user.userInfo.gold += 10;
            object afterRetry = Persist( backend );
            var firstServerState = Copy( baseUser );
            firstServerState.gold += 10;
            Set( backend, "userInfo", firstServerState );
            user.userInfo = Copy( firstServerState );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ), "First timed-out submission remains a valid server state after retry and another queued edit" );
            check( user.userInfo.gold == baseUser.gold + 30, "Multiple unanswered submissions recover latest queued total exactly once" );
            object replay = Persist( backend );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ), "Another recovery attempt retains older unanswered submissions" );
            check( user.userInfo.gold == baseUser.gold + 30, "Recovery replay never adds the pending delta twice" );
            for( int retry = 0; retry < 5; retry++ )
            {
                replay = Persist( backend );
                Set( backend, "pendingSaveInProgress", replay );
            }
            check( ( ( List<string[]> ) Get( replay, "history" ) ).Count <= 3, "Unchanged repeated retries do not duplicate persisted history" );
            Call( backend, "ClearPendingSave", ( string ) Get( replay, "id" ) );
            Set( backend, "pendingSaveInProgress", null );
            Set( backend, "userInfo", Copy( baseUser ) );
            user.userInfo = Copy( baseUser );
            object acknowledged = Persist( backend );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ) && File.Exists( path ) == false, "Already committed target clears stale acknowledgment file without replay" );

            user.userInfo.gold += 30;
            object conflict = Persist( backend );
            var unrelatedServer = Copy( baseUser );
            unrelatedServer.gold += 99;
            Set( backend, "userInfo", unrelatedServer );
            user.userInfo = Copy( unrelatedServer );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ) == false, "Unexpected newer server state rejects stale journal replay (expected error log)" );
            check( user.userInfo.gold == unrelatedServer.gold && File.Exists( path ), "Conflict preserves server model and recovery file for diagnosis" );
            Call( backend, "ClearPendingSave", ( string ) Get( conflict, "id" ) );

            Set( backend, "userInfo", Copy( baseUser ) );
            user.userInfo = Copy( baseUser );
            string otherAccount = originalAccount + "-edge-other-account";
            user.userGamerID = otherAccount;
            string otherPath = ( string ) Call( backend, "GetPendingSavePath" );
            check( otherPath != path && ( bool ) Call( backend, "TryRestorePendingSave" ), "Separate account never reads the original account journal" );
            user.userGamerID = originalAccount;

            File.WriteAllText( path, "{" );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ) == false, "Malformed journal stops recovery instead of silently discarding progress (expected error log)" );
            check( File.ReadAllText( path ) == "{" && user.userInfo.gold == baseUser.gold, "Malformed journal neither mutates data nor deletes its evidence" );
            File.Delete( path );

            object wrongAccount = Persist( backend );
            Set( wrongAccount, "account", otherAccount );
            File.WriteAllText( path, JsonConvert.SerializeObject( wrongAccount ) );
            check( ( bool ) Call( backend, "TryRestorePendingSave" ) == false, "Embedded account mismatch rejects journal even at matching filename (expected error log)" );
            File.Delete( path );
            results.Add( "EXPECTED_ERROR_LOGS 3: stale server conflict, malformed file, embedded account mismatch" );
        }
        finally
        {
            user.userGamerID = originalAccount;
            user.userInfo = originalUser;
            user.dungeonInfo = originalDungeon;
            Set( user, "buildingInfo", originalBuilding );
            user.equipInfo = originalEquip;
            Set( backend, "userInfo", originalSavedUser );
            Set( backend, "dungeonInfo", originalSavedDungeon );
            Set( backend, "equipInfo", originalSavedEquip );
            Set( backend, "savedBuildingInfo", originalSavedBuilding );
            Set( backend, "pendingSaveInProgress", null );
            Set( backend, "saveRequested", originalRequested );
            Set( backend, "buildingSaveRequiresMigration", originalMigration );
            Set( backend, "<LastSaveError>k__BackingField", originalError );
            Set( backend, "<IsBackendLoggedIn>k__BackingField", true );
            if( File.Exists( path ) )
                File.Delete( path );
        }
        return results;
    }
}

```
