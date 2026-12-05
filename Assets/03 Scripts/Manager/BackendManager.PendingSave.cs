using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public partial class BackendManager
{
    [Serializable]
    class PendingSaveData
    {
        public int version = 1;
        public string id;
        public string account;
        public string[] baseline;
        public string[] previous;
        public List<string[]> history;
        public string[] target;
    }

    PendingSaveData pendingSaveInProgress;

    string GetPendingSavePath()
    {
        string account = UserManager.Ins.userGamerID;
        if( string.IsNullOrEmpty( account ) )
            throw new InvalidOperationException( "저장 복구 계정 정보가 없습니다." );

        using( var hash = SHA256.Create() )
        {
            string key = BitConverter.ToString( hash.ComputeHash( Encoding.UTF8.GetBytes( account ) ) ).Replace( "-", "" );
            return Path.Combine( Application.persistentDataPath, "PendingSaves", key + ".json" );
        }
    }

    string[] GetPendingSaveState( bool saved )
    {
        var user = UserManager.Ins;
        return new[]
        {
            JsonConvert.SerializeObject( saved ? userInfo : user.userInfo ),
            JsonConvert.SerializeObject( saved ? dungeonInfo : user.dungeonInfo ),
            saved ? savedBuildingInfo : JsonConvert.SerializeObject( user.buildingInfo ),
            JsonConvert.SerializeObject( saved ? equipInfo : user.equipInfo ),
        };
    }

    bool IsSamePendingState( string left, string right )
    {
        return left != null && right != null && JToken.DeepEquals( JToken.Parse( left ), JToken.Parse( right ) );
    }

    bool TryPersistPendingSave( out PendingSaveData pending )
    {
        pending = null;
        try
        {
            pending = new PendingSaveData()
            {
                id = Guid.NewGuid().ToString( "N" ),
                account = UserManager.Ins.userGamerID,
                baseline = GetPendingSaveState( true ),
                previous = pendingSaveInProgress?.target,
                history = GetPendingSaveHistory(),
                target = GetPendingSaveState( false ),
            };
            string path = GetPendingSavePath();
            Directory.CreateDirectory( Path.GetDirectoryName( path ) );
            byte[] bytes = Encoding.UTF8.GetBytes( JsonConvert.SerializeObject( pending ) );
            string temporaryPath = path + ".tmp";
            using( var stream = new FileStream( temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None ) )
            {
                stream.Write( bytes, 0, bytes.Length );
                stream.Flush( true );
            }
            if( File.Exists( path ) )
                File.Replace( temporaryPath, path, null );
            else
                File.Move( temporaryPath, path );

            return true;
        }
        catch( Exception exception )
        {
            OnSaveFailed( "[Backend] Pending save write failed: " + exception.GetType().Name );
            return false;
        }
    }

    List<string[]> GetPendingSaveHistory()
    {
        if( pendingSaveInProgress == null )
            return null;

        var history = pendingSaveInProgress.history == null ? new List<string[]>() : new List<string[]>( pendingSaveInProgress.history );
        string[] previous = pendingSaveInProgress.previous;
        if( previous == null )
            return history;

        foreach( var state in history )
        {
            bool isSame = true;
            for( int i = 0; i < previous.Length; i++ )
                isSame &= IsSamePendingState( state[ i ], previous[ i ] );

            if( isSame )
                return history;
        }
        history.Add( previous );
        return history;
    }

    void ClearPendingSave( string id )
    {
        try
        {
            string path = GetPendingSavePath();
            if( File.Exists( path ) == false )
                return;

            var pending = JsonConvert.DeserializeObject<PendingSaveData>( File.ReadAllText( path ) );
            if( pending != null && pending.id == id )
                File.Delete( path );
        }
        catch( Exception exception )
        {
            // 서버 확인 후 삭제 실패는 재접속 시 동일 상태 비교로 정리한다.
            Debug.LogWarning( "[Backend] Pending save cleanup deferred: " + exception.GetType().Name );
        }
    }

    bool TryRestorePendingSave()
    {
        try
        {
            string path = GetPendingSavePath();
            if( File.Exists( path ) == false )
                return true;

            var pending = JsonConvert.DeserializeObject<PendingSaveData>( File.ReadAllText( path ) );
            int count = RequiredGameData.Count;
            if( pending == null || pending.version != 1 || string.IsNullOrEmpty( pending.id ) || pending.account != UserManager.Ins.userGamerID || pending.baseline?.Length != count || pending.target?.Length != count || ( pending.previous != null && pending.previous.Length != count ) )
                throw new InvalidDataException( "Pending save format mismatch." );

            if( pending.history != null )
            {
                foreach( var state in pending.history )
                {
                    if( state == null || state.Length != count )
                        throw new InvalidDataException( "Pending save history format mismatch." );
                }
            }

            string[] current = GetPendingSaveState( true );
            bool isAlreadySaved = true;
            for( int i = 0; i < count; i++ )
            {
                bool isTarget = IsSamePendingState( current[ i ], pending.target[ i ] );
                isAlreadySaved &= isTarget;
                if( isTarget || IsSamePendingState( current[ i ], pending.baseline[ i ] ) || ( pending.previous != null && IsSamePendingState( current[ i ], pending.previous[ i ] ) ) )
                    continue;

                bool isSubmitted = pending.history != null && pending.history.Exists( state => IsSamePendingState( current[ i ], state[ i ] ) );
                if( isSubmitted )
                    continue;

                throw new InvalidDataException( "Server state differs from pending save. Table: " + RequiredGameData[ i ] );
            }
            if( isAlreadySaved )
            {
                ClearPendingSave( pending.id );
                return true;
            }

            // 모든 테이블을 검증한 뒤 반영한다. 보상 함수를 다시 호출하지 않는다.
            var savedUser = userInfo;
            var savedDungeon = dungeonInfo;
            var savedEquip = equipInfo;
            bool requiresMigration = buildingSaveRequiresMigration;
            try
            {
                for( int i = 0; i < count; i++ )
                    ApplyLoadedData( RequiredGameData[ i ], LitJson.JsonMapper.ToObject( pending.target[ i ] ) );
            }
            finally
            {
                userInfo = savedUser;
                dungeonInfo = savedDungeon;
                equipInfo = savedEquip;
                buildingSaveRequiresMigration = requiresMigration;
            }

            saveRequested = true;
            pendingSaveInProgress = pending;
            Debug.Log( "[Backend] Pending save restored. Retrying absolute snapshot." );
            SaveData();
            return true;
        }
        catch( Exception exception )
        {
            LastSaveError = "[Backend] Pending save recovery requires retry: " + exception.GetType().Name;
            Debug.LogError( LastSaveError );
            return false;
        }
    }

    void NotifyGameDataLoaded( EGameData eGameData )
    {
        if( IsGameDataReady && TryRestorePendingSave() == false )
        {
            loadedGameData.Remove( eGameData );
            OnLoadGameDataFailed.OnNext( eGameData );
            return;
        }
        OnGetLoadData.OnNext( eGameData );
    }
}
