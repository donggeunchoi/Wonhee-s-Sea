# PMPlayChecks.cs

원본 파일 `Docs/QualityChecks/PMPlayChecks.cs.txt`

원본 SHA256 `0311B01F8327C8BE212FFA98CC7523444C0138C02B3AA72DB54B2EC6359F22A9`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class PMPlayChecks
{
    const string KEY = "PMQualityPlay";
    static readonly List<string> results = new List<string>();
    static double deadline;
    static int expectedGold;
    static int purchasedId;
    static ELanguage originalLanguage;
    static bool reconnect;
    static bool languageCaptured;

    static PMPlayChecks()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    public static void Run() { Begin( false ); }
    public static void RunReconnect() { Begin( true ); }
    public static void RunEmployee() { SessionState.SetBool( KEY + "Employee", true ); Begin( true ); }

    static void Begin( bool isReconnect )
    {
        SessionState.SetBool( KEY, true );
        SessionState.SetBool( KEY + "Reconnect", isReconnect );
        SessionState.SetInt( KEY + "Phase", 0 );
        SessionState.SetInt( KEY + "Exit", 1 );
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }

    static T Field<T>( object owner, string name )
    {
        return ( T ) owner.GetType().GetField( name, BindingFlags.NonPublic | BindingFlags.Instance ).GetValue( owner );
    }

    static void Call( object owner, string name, params object[] args )
    {
        owner.GetType().GetMethod( name, BindingFlags.NonPublic | BindingFlags.Instance ).Invoke( owner, args );
    }

    static void Check( bool success, string message )
    {
        if( success == false )
            throw new Exception( message );
        results.Add( "PASS " + message );
    }

    static void OnLog( string message, string trace, LogType type )
    {
        if( SessionState.GetBool( KEY, false ) && type == LogType.Exception )
            results.Add( "RUNTIME_EXCEPTION " + message );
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
            if( EditorApplication.timeSinceStartup > deadline )
                throw new Exception( "Runtime QA deadline exceeded in phase " + phase );

            reconnect = SessionState.GetBool( KEY + "Reconnect", false );
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || Field<bool>( login, "isInitDone" ) == false )
                    return;

                Call( login, "ShowRetry", StringID.CHART_FAILED, false );
                var guest = Field<Button>( login, "btAuthGuest" );
                Check( Field<GameObject>( login, "objAuthGroup" ).activeSelf, "Actual retry button group is visible" );
                var label = guest.GetComponentInChildren<TMP_Text>( true );
                var legacyLabel = guest.GetComponentInChildren<Text>( true );
                Check( ( label != null ? label.text : legacyLabel.text ) == UserManager.Ins.GetString( StringID.RETRY ), "Actual retry label is localized" );
                login.GetType().GetField( "isDataLoadFailed", BindingFlags.NonPublic | BindingFlags.Instance ).SetValue( login, false );
                Call( login, "ReflashRetryButton", false );
                guest.onClick.Invoke();
                SessionState.SetInt( KEY + "Phase", 1 );
                results.Add( "Guest login requested through real button" );
                return;
            }

            if( phase == 1 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" )
                    return;
                Check( BackendManager.Ins.IsBackendLoggedIn && BackendManager.Ins.IsGameDataReady, "Real authentication and all required game tables loaded" );
                Check( BackendManager.Ins.IsGuestAccount, "Guest account used for runtime QA" );
                Time.timeScale = 0f;
                originalLanguage = UserManager.Ins.currentLanguage;
                languageCaptured = true;
                if( SessionState.GetBool( KEY + "Employee", false ) )
                {
                    PMEmployeeFixtures.Run( Check );
                    Check( results.Exists( line => line.StartsWith( "RUNTIME_EXCEPTION" ) ) == false, "No runtime exception in employee fixture checks" );
                    Finish( true );
                    return;
                }
                if( reconnect )
                {
                    var baseline = File.ReadAllLines( "QualityResults/purchase-baseline.txt" );
                    purchasedId = int.Parse( baseline[ 0 ] );
                    expectedGold = int.Parse( baseline[ 1 ] );
                    Check( UserManager.Ins.equipInfo.TryGetWeaponLevel( purchasedId, out int level ) && level == 0, "Purchased weapon restored after new Editor process and login" );
                    Check( UserManager.Ins.userInfo.gold == expectedGold, "Purchase gold deduction restored from real server" );
                    Finish( true );
                    return;
                }

                var ui = UnityEngine.Object.FindObjectOfType<UIManager>();
                ui.OnClickStore();
                var shop = UnityEngine.Object.FindObjectOfType<PopupBoxShop>();
                Check( shop != null, "Actual shop opens" );
                int icons = 0;
                foreach( EStoreType type in Enum.GetValues( typeof( EStoreType ) ) )
                {
                    Call( shop, "InitData", type );
                    foreach( var content in shop.GetComponentsInChildren<ShopItemContent>( true ) )
                    {
                        if( content.gameObject.activeInHierarchy == false )
                            continue;
                        var image = Field<Image>( content, "imgIcon" );
                        Check( image != null && image.sprite != null, "Shop icon " + Field<StoreData>( content, "storeData" ).targetId );
                        icons++;
                    }
                }
                Check( icons == JsonManager.Ins.GetJson<StoreData>().Count, "Every real shop entry has a loaded Sprite" );
                ui.OnClickSetting();
                string[][] labels = { new[] { "한국어", "영어", "중국어", "일본어" }, new[] { "Korean", "English", "Chinese", "Japanese" }, new[] { "韩语", "英语", "中文", "日语" }, new[] { "韓国語", "英語", "中国語", "日本語" } };
                for( int language = 0; language < 4; language++ )
                {
                    GameObject.Find( "Language" + ( ELanguage ) language ).GetComponent<Button>().onClick.Invoke();
                    for( int button = 0; button < 4; button++ )
                        Check( GameObject.Find( "Language" + ( ELanguage ) button ).GetComponentInChildren<TMP_Text>().text == labels[ language ][ button ], "Runtime language label " + language + "/" + button );
                }
                ui.OnClickLanguage( ( int ) originalLanguage );
                ui.OnClickCloseSetting();

                var stores = JsonManager.Ins.GetJson<StoreData>();
                var candidate = stores.Find( item => item.storeType == ( int ) EStoreType.Equipment && item.sellCost >= 0 && item.sellCost <= UserManager.Ins.userInfo.gold && UserManager.Ins.equipInfo.TryGetWeaponLevel( item.targetId, out _ ) == false );
                Check( candidate != null, "Affordable unowned weapon fixture exists" );
                Call( shop, "InitData", EStoreType.Equipment );
                ShopItemContent selected = null;
                foreach( var content in shop.GetComponentsInChildren<ShopItemContent>( true ) )
                {
                    if( content.gameObject.activeInHierarchy && Field<StoreData>( content, "storeData" ).storeId == candidate.storeId )
                        selected = content;
                }
                Check( selected != null && Field<Button>( selected, "btBuy" ).interactable, "Actual weapon purchase button is available" );
                purchasedId = candidate.targetId;
                expectedGold = UserManager.Ins.userInfo.gold - candidate.sellCost;
                Field<Button>( selected, "btBuy" ).onClick.Invoke();
                Check( UserManager.Ins.userInfo.gold == expectedGold && UserManager.Ins.equipInfo.TryGetWeaponLevel( purchasedId, out int purchasedLevel ) && purchasedLevel == 0, "Actual purchase grants weapon and charges exact cost" );
                Field<Button>( selected, "btBuy" ).onClick.Invoke();
                Check( UserManager.Ins.userInfo.gold == expectedGold, "Duplicate owned weapon purchase does not charge again" );
                File.WriteAllLines( "QualityResults/purchase-baseline.txt", new[] { purchasedId.ToString(), expectedGold.ToString() } );
                SessionState.SetInt( KEY + "Phase", 2 );
                return;
            }

            if( phase == 2 )
            {
                if( BackendManager.Ins.IsSaving )
                    return;
                Check( BackendManager.Ins.LastSaveError == string.Empty, "Real purchase save callback succeeded" );
                Check( results.Exists( line => line.StartsWith( "RUNTIME_EXCEPTION" ) ) == false, "No runtime exception during actual login/shop/language/purchase" );
                Finish( true );
            }
        }
        catch( Exception exception )
        {
            results.Add( "FAIL " + exception );
            Finish( false );
        }
    }

    static void Finish( bool success )
    {
        if( languageCaptured && UserManager.Ins != null )
            UserManager.Ins.SetLanguage( originalLanguage );

        Directory.CreateDirectory( "QualityResults" );
        File.WriteAllLines( SessionState.GetBool( KEY + "Employee", false ) ? "QualityResults/employee-play.txt" : reconnect ? "QualityResults/reconnect-play.txt" : "QualityResults/login-shop-play.txt", results );
        Debug.Log( "[PM_PLAY] " + ( success ? "PASS" : "FAIL" ) + " checks=" + results.Count + " reconnect=" + reconnect );
        Time.timeScale = 1f;
        SessionState.SetInt( KEY + "Exit", success ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }
}

```
