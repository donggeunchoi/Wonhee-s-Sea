# S21 별도 Android 런타임 검사

일반 앱에 삽입하지 않은 별도 검증 패키지 com.wonheessea.validation의 실행 코드. 현재 게임 소스를 그대로 컴파일한 격리 Unity 프로젝트의 빈 씬에서 실행한다. BackendManager 생성·SDK 로그인·게임 서버 쓰기를 하지 않으며, 메모리 사용자/매대/인벤토리만 사용한다. 결과는 별도 앱의 persistentDataPath/S21FixChecks.txt와 Android 로그에 기록한다.

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

public class S21FixRuntimeTemporary : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    int passed, failed;
    static object Get( object owner, string name ) => owner.GetType().GetField( name, flags ).GetValue( owner );
    static void Set( object owner, string name, object value ) => owner.GetType().GetField( name, flags ).SetValue( owner, value );
    void Check( bool condition, string name )
    {
        if( condition ) passed++; else failed++;
        results.Add( ( condition ? "PASS " : "FAIL " ) + name );
    }
    void Start()
    {
        Application.runInBackground = true;
        try
        {
            var baseline = new PDungeonInfo();
            Check( !baseline.IsDifferent( new PDungeonInfo() ), "Dungeon identical values" );
            Check( !baseline.IsDifferent( baseline ), "Dungeon same instance" );
            Check( baseline.IsDifferent( null ), "Dungeon missing saved snapshot" );
            Check( baseline.IsDifferent( new PDungeonInfo { HP = baseline.HP + 1 } ), "Dungeon HP change" );
            Check( baseline.IsDifferent( new PDungeonInfo { Attack = baseline.Attack + 1 } ), "Dungeon attack change" );
            Check( baseline.IsDifferent( new PDungeonInfo { Speed = baseline.Speed + 1 } ), "Dungeon SPEED change" );
            Check( baseline.IsDifferent( new PDungeonInfo { Oxygen = baseline.Oxygen + 1 } ), "Dungeon OXYGEN change" );
            Check( baseline.IsDifferent( new PDungeonInfo { HPRegen = baseline.HPRegen + 1 } ), "Dungeon REGEN change" );
            Check( new PDungeonInfo { Speed = 3, Oxygen = 150, HPRegen = 2 }.IsDifferent( baseline ), "Dungeon combined change" );
            var restored = JsonConvert.DeserializeObject<PDungeonInfo>( JsonConvert.SerializeObject( new PDungeonInfo { Speed = 3, Oxygen = 150, HPRegen = 2 } ) );
            Check( !restored.IsDifferent( new PDungeonInfo { Speed = 3, Oxygen = 150, HPRegen = 2 } ), "Dungeon restored snapshot" );

            var user = new GameObject( "Offline validation user" ).AddComponent<UserManager>();
            user.enabled = false;
            user.buildingInfo.Normalize();
            user.buildingInfo.UnlockedStands[ "D39998" ] = 1;
            var shelf = new GameObject( "Offline validation shelf" ).AddComponent<StorageStand>();
            shelf.enabled = false;
            var text = new GameObject( "Validation count" ).AddComponent<TextMeshProUGUI>();
            Set( shelf, "standID", 39998 );
            Set( shelf, "displayStandData", new DisplayStandData { standId = 39998, sellingitem = 20001 } );
            Set( shelf, "maxCapacity", 3 ); Set( shelf, "current", 1 ); Set( shelf, "countText", text ); Set( shelf, "useWorldStack", false );
            user.buildingInfo.SetProduct( 39998, "20001", 1 );
            string saved = JsonConvert.SerializeObject( user.buildingInfo );
            text.text = "unchanged";
            Check( !shelf.TryAddStock( 3 ) && ( int ) Get( shelf, "current" ) == 1, "Stock insufficient space: unchanged" );
            Check( saved == JsonConvert.SerializeObject( user.buildingInfo ), "Stock rejected add: saved data unchanged" );
            Check( text.text == "unchanged", "Stock rejected add: UI unchanged" );
            Check( !shelf.TryAddStock( int.MaxValue ) && ( int ) Get( shelf, "current" ) == 1, "Stock huge amount: no overflow" );
            Check( shelf.TryAddStock( 0 ) && shelf.TryAddStock( -1 ) && ( int ) Get( shelf, "current" ) == 1, "Stock nonpositive no-op" );
            Check( shelf.TryAddStock( 2 ) && ( int ) Get( shelf, "current" ) == 3 && shelf.FreeSpace == 0, "Stock exact capacity" );
            Check( user.buildingInfo.Products[ "D39998" ][ 0 ].count == 3 && text.text == "3/3", "Stock successful capture and UI" );
            saved = JsonConvert.SerializeObject( user.buildingInfo );
            Check( !shelf.TryAddStock( 1 ) && ( int ) Get( shelf, "current" ) == 3 && saved == JsonConvert.SerializeObject( user.buildingInfo ), "Stock full shelf: unchanged" );
            Set( shelf, "current", 0 ); Set( shelf, "maxCapacity", 0 );
            Check( !shelf.TryAddStock( 1 ) && ( int ) Get( shelf, "current" ) == 0, "Stock zero capacity" );
            Set( shelf, "maxCapacity", 3 );
            Check( shelf.TryAddStock( 1 ) && ( int ) Get( shelf, "current" ) == 1 && shelf.FreeSpace == 2, "Stock below capacity" );
            Set( shelf, "current", 0 ); Set( shelf, "maxCapacity", 2 );
            var inventory = new GameObject( "Offline transfer source" ).AddComponent<Inventory>();
            inventory.SetCarryCapacity( 1, 3 ); inventory.TryAdd( "20001", 3 );
            Check( !inventory.TryRemoveAndApply( "20001", 3, () => shelf.TryAddStock( 3 ) ) && inventory.CountOf( "20001" ) == 3 && ( int ) Get( shelf, "current" ) == 0, "Stock transfer rejected: total conserved" );
            Set( shelf, "maxCapacity", 3 );
            Check( inventory.TryRemoveAndApply( "20001", 3, () => shelf.TryAddStock( 3 ) ) && inventory.CountOf( "20001" ) == 0 && ( int ) Get( shelf, "current" ) == 3, "Stock retry: no duplication" );
            Set( shelf, "current", 0 ); Set( shelf, "maxCapacity", 2 ); inventory.TryAdd( "20001", 3 );
            Check( !shelf.TryDepositInput( inventory, "20001", 3 ) && inventory.CountOf( "20001" ) == 3 && ( int ) Get( shelf, "current" ) == 0, "Stock existing deposit rejects whole" );
            shelf.Interact( inventory );
            Check( inventory.CountOf( "20001" ) == 1 && ( int ) Get( shelf, "current" ) == 2, "Stock existing interaction: bounded add" );
            Check( user.buildingInfo.Products[ "D39998" ][ 0 ].count == 2, "Stock bounded deposit captured" );
        }
        catch( Exception exception )
        {
            failed++;
            results.Add( "TEST_ERROR " + exception );
        }
        results.Insert( 0, $"S21_FIX_RESULTS PASS={passed} FAIL={failed}" );
        results.Insert( 1, SystemInfo.deviceModel + " / " + SystemInfo.operatingSystem );
        results.Insert( 2, "OFFLINE separate package; no login/backend/server writes" );
        File.WriteAllLines( Path.Combine( Application.persistentDataPath, "S21FixChecks.txt" ), results );
        foreach( string line in results ) Debug.Log( "[S21_FIX_CHECK] " + line );
    }
    void OnGUI()
    {
        GUI.Box( new Rect( 0, 0, Screen.width, Screen.height ), "" );
        var style = new GUIStyle( GUI.skin.label ) { fontSize = 26, wordWrap = true };
        style.normal.textColor = failed == 0 ? Color.green : Color.yellow;
        GUI.Label( new Rect( 24, 50, Screen.width - 48, Screen.height - 80 ), string.Join( "\n", results ), style );
    }
}
```
