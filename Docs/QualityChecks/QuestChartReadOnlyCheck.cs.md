# QuestChartReadOnlyCheck.cs

원본 파일 `Docs/QualityChecks/QuestChartReadOnlyCheck.cs.txt`

원본 SHA256 `2744BFDDB249CC0026BA1EED7BC99EAB66633136BBC2ECDD8CC73B75C2FA1CEC`

```csharp
using System;
using System.IO;
using BackEnd;
using UnityEditor;

public static class QuestChartReadOnlyCheck
{
    public static void Run()
    {
        const string report = "QualityResults/quest-chart-read-only.txt";
        Directory.CreateDirectory( "QualityResults" );
        try
        {
            var initialized = Backend.Initialize();
            if( initialized == null || initialized.IsSuccess() == false )
                throw new Exception( "SDK initialization failed; no login or game data changes requested." );

            string account = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_ID" );
            string password = Environment.GetEnvironmentVariable( "WONHEE_QUEST_QA_PASSWORD" );
            if( string.IsNullOrEmpty( account ) || account.StartsWith( "qaq", StringComparison.Ordinal ) == false || string.IsNullOrEmpty( password ) )
                throw new Exception( "Dedicated quest test credentials missing." );
            var login = Backend.BMember.CustomLogin( account, password );
            if( login == null || login.IsSuccess() == false )
            {
                var created = Backend.BMember.CustomSignUp( account, password, "Quest persistence verification" );
                if( created == null || created.IsSuccess() == false )
                    throw new Exception( "Dedicated test account creation failed." );
                login = Backend.BMember.CustomLogin( account, password );
            }
            if( login == null || login.IsSuccess() == false )
                throw new Exception( "Dedicated quest test login failed." );

            var response = Backend.Chart.GetChartContents( "282342" );
            if( response == null || response.IsSuccess() == false )
                throw new Exception( "Read-only chart request failed; no login or game data changes requested." );

            var rows = response.FlattenRows();
            if( rows == null || rows.Count != 10 )
                throw new Exception( "Expected 10 deployed quests." );

            string[] columns = { "QuestID", "CollectionType1", "CollectionType2", "CollectionType3", "Value", "InVaccum", "RewardType1", "RewardType2", "RewardCount" };
            for( int i = 0; i < rows.Count; i++ )
            {
                foreach( string column in columns )
                {
                    if( rows[ i ].ContainsKey( column ) == false )
                        throw new Exception( "Missing deployed column " + column );
                }
                if( int.Parse( rows[ i ][ "QuestID" ].ToString() ) != i + 1 || int.Parse( rows[ i ][ "Value" ].ToString() ) <= 0 || int.Parse( rows[ i ][ "RewardType1" ].ToString() ) != 6 || int.Parse( rows[ i ][ "RewardType2" ].ToString() ) != -1 || int.Parse( rows[ i ][ "RewardCount" ].ToString() ) != 100 )
                    throw new Exception( "Deployed ID, goal or reward differs at row " + i );
            }

            int[] kinds = { 8, 7, 9, 5 };
            int[] targets = { 2, 10000, 1000, 1 };
            for( int i = 0; i < 4; i++ )
            {
                var row = rows[ i ];
                if( int.Parse( row[ "QuestID" ].ToString() ) != i + 1 || int.Parse( row[ "CollectionType1" ].ToString() ) != kinds[ i ] || int.Parse( row[ "CollectionType2" ].ToString() ) != targets[ i ] )
                    throw new Exception( "Deployed quest target differs at index " + i );
            }
            if( int.Parse( rows[ 2 ][ "InVaccum" ].ToString() ) != 1 || int.Parse( rows[ 3 ][ "CollectionType3" ].ToString() ) != 20000 )
                throw new Exception( "Deployed cumulative facility or ingredient key differs." );

            File.WriteAllText( report, "PASS Dedicated quest test account authenticated without guest login or game data writes.\nPASS Live chart 282342 has 10 quests and all nine required columns; targets 1-4 match specification.\nPASS All IDs 1-10, positive goal amounts and 100-gold chart rewards match specification.\nPASS Quest 3 InVaccum=1; Quest 4 CollectionType3=20000.\nNOT RUN Gameplay, rewards, save, reconnect, shutdown recovery in this read-only check.\n" );
            EditorApplication.Exit( 0 );
        }
        catch( Exception exception )
        {
            File.WriteAllText( report, "FAIL " + exception.Message + "\nNOT RUN Gameplay and server save verification.\n" );
            EditorApplication.Exit( 1 );
        }
    }
}

```
