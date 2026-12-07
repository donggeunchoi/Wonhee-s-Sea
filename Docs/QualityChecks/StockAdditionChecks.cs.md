# 재고 추가 원자성 검사

FullGameAudit.cs.md의 Customer 검사 앞에 삽입한 Unity 플레이 검사 구간. 기존 Get/Set/Check 도우미와 user를 사용한다. 비공개 buildingInfo는 리플렉션으로 읽으며 제품 API는 바꾸지 않는다.

```csharp
        Case( "Storage whole-add atomicity and transfer conservation", () =>
        {
            var shelf = new GameObject( "QA Atomic shelf" ).AddComponent<StorageStand>();
            shelf.enabled = false;
            var text = new GameObject( "QA Shelf count" ).AddComponent<TextMeshProUGUI>();
            Set( shelf, "standID", 39998 );
            Set( shelf, "displayStandData", new DisplayStandData { standId = 39998, sellingitem = 20001 } );
            Set( shelf, "maxCapacity", 3 );
            Set( shelf, "current", 1 );
            Set( shelf, "countText", text );
            Set( shelf, "useWorldStack", false );
            (( PBuildingInfo ) Get( user, "buildingInfo" )).Normalize();
            (( PBuildingInfo ) Get( user, "buildingInfo" )).UnlockedStands[ "D39998" ] = 1;
            (( PBuildingInfo ) Get( user, "buildingInfo" )).SetProduct( 39998, "20001", 1 );
            string saved = Newtonsoft.Json.JsonConvert.SerializeObject( (( PBuildingInfo ) Get( user, "buildingInfo" )) );
            text.text = "unchanged";
            Check( !shelf.TryAddStock( 3 ) && ( int ) Get( shelf, "current" ) == 1, "stock insufficient space rejects entire add" );
            Check( saved == Newtonsoft.Json.JsonConvert.SerializeObject( (( PBuildingInfo ) Get( user, "buildingInfo" )) ), "stock rejected add preserves saved building data" );
            Check( text.text == "unchanged", "stock rejected add does not refresh UI" );
            Check( !shelf.TryAddStock( int.MaxValue ) && ( int ) Get( shelf, "current" ) == 1, "stock huge amount rejects without overflow" );
            Check( shelf.TryAddStock( 0 ) && shelf.TryAddStock( -1 ) && ( int ) Get( shelf, "current" ) == 1, "stock existing nonpositive no-op contract preserved" );
            Check( shelf.TryAddStock( 2 ) && ( int ) Get( shelf, "current" ) == 3 && shelf.FreeSpace == 0, "stock exact remaining capacity succeeds" );
            Check( (( PBuildingInfo ) Get( user, "buildingInfo" )).Products[ "D39998" ][ 0 ].count == 3 && text.text == "3/3", "stock success captures exact count and refreshes UI" );
            saved = Newtonsoft.Json.JsonConvert.SerializeObject( (( PBuildingInfo ) Get( user, "buildingInfo" )) );
            Check( !shelf.TryAddStock( 1 ) && ( int ) Get( shelf, "current" ) == 3 && saved == Newtonsoft.Json.JsonConvert.SerializeObject( (( PBuildingInfo ) Get( user, "buildingInfo" )) ), "stock full shelf rejects without mutation" );
            Set( shelf, "current", 0 ); Set( shelf, "maxCapacity", 0 );
            Check( !shelf.TryAddStock( 1 ) && ( int ) Get( shelf, "current" ) == 0, "stock zero capacity rejects whole add" );
            Set( shelf, "maxCapacity", 3 );
            Check( shelf.TryAddStock( 1 ) && ( int ) Get( shelf, "current" ) == 1 && shelf.FreeSpace == 2, "stock below capacity adds requested amount only" );
            Set( shelf, "current", 0 ); Set( shelf, "maxCapacity", 2 );
            var inventory = new GameObject( "QA Transfer source" ).AddComponent<Inventory>();
            inventory.SetCarryCapacity( 1, 3 ); inventory.TryAdd( "20001", 3 );
            Check( !inventory.TryRemoveAndApply( "20001", 3, () => shelf.TryAddStock( 3 ) ) && inventory.CountOf( "20001" ) == 3 && ( int ) Get( shelf, "current" ) == 0, "stock rejected transfer conserves source plus destination" );
            Set( shelf, "maxCapacity", 3 );
            Check( inventory.TryRemoveAndApply( "20001", 3, () => shelf.TryAddStock( 3 ) ) && inventory.CountOf( "20001" ) == 0 && ( int ) Get( shelf, "current" ) == 3, "stock retry transfers once without duplication" );
            Set( shelf, "current", 0 ); Set( shelf, "maxCapacity", 2 );
            inventory.TryAdd( "20001", 3 );
            Check( !shelf.TryDepositInput( inventory, "20001", 3 ) && inventory.CountOf( "20001" ) == 3 && ( int ) Get( shelf, "current" ) == 0, "stock existing deposit rejects oversized transfer without mutation" );
            shelf.Interact( inventory );
            Check( inventory.CountOf( "20001" ) == 1 && ( int ) Get( shelf, "current" ) == 2, "stock existing player interaction deposits bounded amount" );
            Check( (( PBuildingInfo ) Get( user, "buildingInfo" )).Products[ "D39998" ][ 0 ].count == 2, "stock existing deposit captures bounded amount" );
        } );
```
