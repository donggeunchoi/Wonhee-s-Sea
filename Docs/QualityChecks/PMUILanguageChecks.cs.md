# PMUILanguageChecks.cs

원본 파일 `Docs/QualityChecks/PMUILanguageChecks.cs.txt`

원본 SHA256 `9894C8787F31558A1966927AC7395143419C6543A37E88E8101C8E7CB94B422D`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class PMUILanguageChecks
{
    const string KEY = "PMUILanguage";
    static readonly List<string> results = new List<string>();
    static double deadline;
    static int frame;
    static int language;
    static UIManager ui;
    static PopupBoxSetting setting;
    static ELanguage original;
    static int exceptions;
    static string originalBgmMuted;
    static int originalBgmMute;

    static PMUILanguageChecks()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        Application.logMessageReceived += ( message, trace, type ) => { if( SessionState.GetBool( KEY, false ) && type == LogType.Exception ) { exceptions++; results.Add( "EXCEPTION " + message ); } };
    }
    public static void RunRender() { SessionState.SetBool( KEY + "Render", true ); Begin(); }
    public static void Run() { SessionState.SetBool( KEY + "Render", false ); Begin(); }
    static void Begin()
    {
        SessionState.SetBool( KEY, true );
        SessionState.SetInt( KEY + "Phase", 0 );
        SessionState.SetInt( KEY + "Original", PlayerPrefs.GetInt( "Language", 0 ) );
        PlayerPrefs.SetInt( "Language", 1 );
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }
    static T Field<T>( object owner, string name ) => ( T ) owner.GetType().GetField( name, BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( owner );
    static void Call( object owner, string name, params object[] args ) => owner.GetType().GetMethod( name, BindingFlags.Instance | BindingFlags.NonPublic ).Invoke( owner, args );
    static void Check( bool valid, string message )
    {
        if( !valid ) throw new Exception( message );
        results.Add( "PASS " + message );
    }
    static void CheckLocalized( GameObject root )
    {
        foreach( var localized in root.GetComponentsInChildren<LocalizedText>( true ) )
        {
            if( !localized.gameObject.activeInHierarchy ) continue;
            var text = localized.GetComponent<TMP_Text>();
            int id = Field<int>( localized, "stringID" );
            Check( text != null && text.text == UserManager.Ins.GetString( id ), "Localized " + language + "/" + root.name + "/" + localized.name + " ID=" + id );
        }
    }
    static void CheckNoKorean( GameObject root )
    {
        if( language == 0 ) return;
        foreach( var text in root.GetComponentsInChildren<TMP_Text>( true ) )
        {
            if( !text.gameObject.activeInHierarchy || text.name == "Nickname" || text.name == "AccountId" ) continue;
            Check( !Regex.IsMatch( text.text ?? string.Empty, "[가-힣]" ), "No Hangul " + language + "/" + root.name + "/" + text.name + " value=" + text.text );
        }
    }
    static void CheckShopBlocksHud( PopupBoxShop shop )
    {
        if( SessionState.GetBool( KEY + "Render", false ) ) return;
        Canvas.ForceUpdateCanvases();
        var bottom = ( RectTransform ) shop.transform.parent.Find( "BottomBackPanel/BottomKategory" );
        var data = new UnityEngine.EventSystems.PointerEventData( UnityEngine.EventSystems.EventSystem.current );
        data.position = RectTransformUtility.WorldToScreenPoint( null, bottom.TransformPoint( bottom.rect.center ) );
        var hits = new List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll( data, hits );
        string diagnostic = " screen=" + Screen.width + "x" + Screen.height + " point=" + data.position + " hits=" + string.Join( ",", hits.ConvertAll( hit => hit.gameObject.name ) );
        Check( hits.Count > 0 && hits[ 0 ].gameObject.transform.IsChildOf( shop.transform ), "Open shop intercepts pointer above underlying bottom HUD" + diagnostic );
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
            if( EditorApplication.timeSinceStartup > deadline ) throw new Exception( "Language QA timeout phase=" + phase );
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || !Field<bool>( login, "isInitDone" ) ) return;
                Check( Field<Button>( login, "btAuthGuest" ).GetComponentInChildren<TMP_Text>().text == UserManager.Ins.GetString( StringID.GUEST_LOGIN ), "Login guest button uses persisted English" );
                foreach( var root in login.gameObject.scene.GetRootGameObjects() ) { CheckLocalized( root ); }
                Field<Button>( login, "btAuthGuest" ).onClick.Invoke();
                SessionState.SetInt( KEY + "Phase", 1 );
                return;
            }
            if( phase == 1 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" ) return;
                if( ++frame < 8 ) return;
                Check( BackendManager.Ins.IsGameDataReady, "Real server game tables loaded" );
                Time.timeScale = 0;
                original = ( ELanguage ) SessionState.GetInt( KEY + "Original", 0 );
                ui = UnityEngine.Object.FindObjectOfType<UIManager>();
                ui.OnClickSetting();
                setting = UnityEngine.Object.FindObjectOfType<PopupBoxSetting>();
                language = 0;
                SessionState.SetInt( KEY + "Phase", 2 );
                return;
            }
            if( phase == 2 )
            {
                ui.OnClickSetting();
                setting.ReflashTap( SettingType.Settings );
                var settingsTap = Field<List<PopupBoxSetting.SettingTap>>( setting, "settingTaps" ).Find( tap => tap.settingType == SettingType.Settings );
                var mute = settingsTap.rectContent.Find( "배경음/Mute" ).GetComponent<Button>();
                originalBgmMute = PlayerPrefs.GetInt( "Settings.BgmVolume.Muted", 0 );
                mute.onClick.Invoke();
                GameObject.Find( "Language" + ( ELanguage ) language ).GetComponent<Button>().onClick.Invoke();
                SessionState.SetInt( KEY + "Phase", 3 );
                return;
            }
            if( phase == 3 )
            {
                Check( UserManager.Ins.currentLanguage == ( ELanguage ) language, "Actual language button selected " + language );
                foreach( var tap in Field<List<PopupBoxSetting.SettingTap>>( setting, "settingTaps" ) )
                {
                    setting.ReflashTap( tap.settingType );
                    Check( tap.btTap.image.sprite != null && AssetDatabase.GetAssetPath( tap.btTap.image.sprite ).EndsWith( "_localized.png" ), "Text-free tab asset " + tap.settingType );
                    CheckLocalized( setting.gameObject );
                    CheckNoKorean( setting.gameObject );
                }
                setting.ReflashTap( SettingType.Settings );
                foreach( var root in SceneManager.GetActiveScene().GetRootGameObjects() )
                {
                    if( root.GetComponentInChildren<UIManager>() != null ) { CheckLocalized( root ); CheckNoKorean( root ); }
                }
                var bottom = new Dictionary<int, int>();
                foreach( var label in UnityEngine.Object.FindObjectsOfType<LocalizedText>() )
                {
                    int id = Field<int>( label, "stringID" );
                    if( id >= 1 && id <= 3 )
                    {
                        bottom[ id ] = 1;
                        var text = label.GetComponent<TMP_Text>();
                        text.ForceMeshUpdate();
                        Check( text.textInfo.lineCount == 1 && !text.isTextOverflowing, "Navigation label fits one line " + language + "/" + id );
                    }
                }
                Check( bottom.Count == 3, "All three bottom navigation labels localized " + language );
                var settingsTap = Field<List<PopupBoxSetting.SettingTap>>( setting, "settingTaps" ).Find( tap => tap.settingType == SettingType.Settings );
                var mute = settingsTap.rectContent.Find( "배경음/Mute" ).GetComponent<Button>();
                Check( mute.GetComponentInChildren<TMP_Text>().text == UserManager.Ins.GetString( originalBgmMute == 0 ? StringID.UNMUTE : StringID.MUTE ), "Mute state survives language change " + language );
                mute.onClick.Invoke();
                Check( PlayerPrefs.GetInt( "Settings.BgmVolume.Muted", 0 ) == originalBgmMute, "Original mute preference restored " + language );
                if( SessionState.GetBool( KEY + "Render", false ) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null ) Capture( "settings-" + ( ELanguage ) language );
                ui.OnClickCloseSetting();
                ui.OnClickStore();
                SessionState.SetInt( KEY + "Phase", 4 );
                return;
            }
            if( phase == 4 )
            {
                var shop = UnityEngine.Object.FindObjectOfType<PopupBoxShop>();
                Check( shop.transform.GetSiblingIndex() == shop.transform.parent.childCount - 1, "Shop opens above bottom panel and all SafeArea siblings" );
                CheckShopBlocksHud( shop );
                foreach( EStoreType type in Enum.GetValues( typeof( EStoreType ) ) )
                {
                    var selectedTab = Field<List<PopupBoxStoreTap>>( shop, "storeTaps" ).Find( tap => tap.storeType == type );
                    selectedTab.btOff.onClick.Invoke();
                    Canvas.ForceUpdateCanvases();
                    Check( selectedTab.btOn.activeSelf, "Actual shop category tab selected " + type );
                    var buttonRect = ( RectTransform ) selectedTab.btOff.transform;
                    var parentRect = ( RectTransform ) buttonRect.parent;
                    var corners = new Vector3[ 4 ];
                    buttonRect.GetWorldCorners( corners );
                    foreach( var corner in corners )
                    {
                        Vector3 point = parentRect.InverseTransformPoint( corner );
                        Check( point.x >= parentRect.rect.xMin - 1 && point.x <= parentRect.rect.xMax + 1 && point.y >= parentRect.rect.yMin - 1 && point.y <= parentRect.rect.yMax + 1, "Category tab remains inside group " + type );
                    }
                    var grid = Field<Transform>( shop, "itemTransform" ).GetComponent<GridLayoutGroup>();
                    Check( grid != null && grid.constraintCount == 2 && grid.cellSize.x > 0, "Responsive two-column shop grid " + type );
                    var scroll = Field<GameObject>( shop, "storeScrollView" ).GetComponent<ScrollRect>();
                    Check( scroll.vertical && !scroll.horizontal, "Vertical item scroll configured " + type );
                    CheckLocalized( shop.gameObject );
                    CheckNoKorean( shop.gameObject );
                    foreach( var content in shop.GetComponentsInChildren<ShopItemContent>( true ) )
                    {
                        if( !content.gameObject.activeInHierarchy ) continue;
                        var item = Field<ItemDataTable>( content, "itemTable" );
                        var priceCorners = new Vector3[ 4 ];
                        var buyCorners = new Vector3[ 4 ];
                        Field<TMP_Text>( content, "txCost" ).rectTransform.GetWorldCorners( priceCorners );
                        ( ( RectTransform ) Field<Button>( content, "btBuy" ).transform ).GetWorldCorners( buyCorners );
                        Check( priceCorners[ 0 ].y > buyCorners[ 1 ].y + 1f, "Price has clear gap above buy button " + item.itemId );
                        Check( Field<TMP_Text>( content, "txName" ).text == UserManager.Ins.GetItemName( item.itemId, item.name ), "Translated real item name " + item.itemId );
                        content.OnPointerClick( new UnityEngine.EventSystems.PointerEventData( UnityEngine.EventSystems.EventSystem.current ) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left } );
                        var detail = UnityEngine.Object.FindObjectOfType<PopupBoxItemInfo>();
                        Check( detail.transform.parent == shop.transform.parent && detail.transform.GetSiblingIndex() > shop.transform.GetSiblingIndex(), "Item detail opens above shop" );
                        if( SessionState.GetBool( KEY + "Render", false ) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null && item.itemId == 50000 ) Capture( "detail-" + ( ELanguage ) language );
                        CheckLocalized( detail.gameObject );
                        CheckNoKorean( detail.gameObject );
                    }
                }
                Field<PopupBoxItemInfo>( shop, "itemInfoPrefab" ).OnClickClose();
                if( SessionState.GetBool( KEY + "Render", false ) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null ) Capture( "shop-" + ( ELanguage ) language );
                shop.transform.Find( "Base/Close" ).GetComponent<Button>().onClick.Invoke();
                Check( !shop.gameObject.activeSelf, "Shop close button action closes panel" );
                Check( !Field<PopupBoxItemInfo>( shop, "itemInfoPrefab" ).gameObject.activeSelf, "Closing shop also closes item detail" );
                ui.OnClickStore();
                Check( shop.transform.GetSiblingIndex() == shop.transform.parent.childCount - 1, "Reopened shop remains above bottom panel" );
                CheckShopBlocksHud( shop );
                shop.transform.Find( "Base/Close" ).GetComponent<Button>().onClick.Invoke();
                language++;
                if( language < 4 ) { SessionState.SetInt( KEY + "Phase", 2 ); return; }
                Check( exceptions == 0, "No runtime exceptions across four languages" );
                Finish( true );
            }
        }
        catch( Exception e ) { results.Add( "FAIL " + e ); Finish( false ); }
    }
    static void Capture( string name )
    {
        var main = Camera.main;
        var target = new RenderTexture( 1080, 1920, 24 );
        var previousTarget = main.targetTexture;
        var previousActive = RenderTexture.active;
        var states = new List<Tuple<Canvas, Vector3, Vector3, Vector2>>();
        var obj = new GameObject( "PM UI Capture" );
        var camera = obj.AddComponent<Camera>();
        var pixels = new Texture2D( 1080, 1920, TextureFormat.RGB24, false );
        try
        {
            main.targetTexture = target;
            main.Render();
            main.targetTexture = previousTarget;
            foreach( var canvas in UnityEngine.Object.FindObjectsOfType<Canvas>() )
            {
                if( canvas.renderMode != RenderMode.ScreenSpaceOverlay ) continue;
                var rect = ( RectTransform ) canvas.transform;
                states.Add( Tuple.Create( canvas, rect.position, rect.localScale, rect.sizeDelta ) );
                canvas.renderMode = RenderMode.WorldSpace;
                rect.position = Vector3.zero;
                rect.localScale = Vector3.one;
                rect.sizeDelta = new Vector2( 1080, 1920 );
            }
            camera.targetTexture = target;
            camera.orthographic = true;
            camera.orthographicSize = 960;
            camera.aspect = 1080f / 1920f;
            camera.transform.position = new Vector3( 0, 0, -2000 );
            camera.nearClipPlane = 1;
            camera.farClipPlane = 4000;
            camera.cullingMask = 1 << 5;
            camera.clearFlags = CameraClearFlags.Depth;
            Canvas.ForceUpdateCanvases();
            foreach( var text in UnityEngine.Object.FindObjectsOfType<TMP_Text>() ) text.ForceMeshUpdate();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels( new Rect( 0, 0, 1080, 1920 ), 0, 0 );
            pixels.Apply();
            Directory.CreateDirectory( "QualityResults/UI" );
            File.WriteAllBytes( "QualityResults/UI/" + name + ".png", pixels.EncodeToPNG() );
        }
        finally
        {
            main.targetTexture = previousTarget;
            foreach( var state in states )
            {
                var rect = ( RectTransform ) state.Item1.transform;
                state.Item1.renderMode = RenderMode.ScreenSpaceOverlay;
                rect.position = state.Item2;
                rect.localScale = state.Item3;
                rect.sizeDelta = state.Item4;
            }
            RenderTexture.active = previousActive;
            UnityEngine.Object.DestroyImmediate( pixels );
            UnityEngine.Object.DestroyImmediate( target );
            UnityEngine.Object.DestroyImmediate( obj );
        }
    }
    static void Finish( bool pass )
    {
        if( UserManager.Ins != null ) UserManager.Ins.SetLanguage( ( ELanguage ) SessionState.GetInt( KEY + "Original", 0 ) );
        Directory.CreateDirectory( "QualityResults" );
        File.WriteAllLines( SessionState.GetBool( KEY + "Render", false ) ? "QualityResults/ui-language-render.txt" : "QualityResults/ui-language-play.txt", results );
        Debug.Log( "[PM_UI_LANGUAGE] " + ( pass ? "PASS" : "FAIL" ) + " records=" + results.Count );
        Time.timeScale = 1;
        SessionState.SetInt( KEY + "Exit", pass ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }
}

```
