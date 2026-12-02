# PMShopTabsChecks.cs

원본 파일 `Docs/QualityChecks/PMShopTabsChecks.cs.txt`

원본 SHA256 `333B5DDCBB398B189F1F74B171F653B8306EBE495B5CFA2D4AD179DDE4423B97`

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
    static int waitUntilFrame;
    static int language;
    static UIManager ui;
    static PopupBoxSetting setting;
    static ELanguage original;
    static int exceptions;
    static PuserInfo savedUser;
    static PEquipInfo savedEquip;
    static HashSet<EGameData> savedLoaded;
    static bool savedSaveRequest;
    static bool actionFixture;
    static StoreData actionStore;
    static ShopItemContent actionContent;
    static int actionGold;
    static int actionEnchant;
    static string originalBgmMuted;
    static int originalBgmMute;

    static PMUILanguageChecks()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        Application.logMessageReceived += ( message, trace, type ) => { if( SessionState.GetBool( KEY, false ) && type == LogType.Exception ) { exceptions++; results.Add( "EXCEPTION " + message ); } };
    }
    public static void RunRender() { SessionState.SetBool( KEY + "Actions", false ); SessionState.SetBool( KEY + "Render", true ); Begin(); }
    public static void Run() { SessionState.SetBool( KEY + "Actions", false ); SessionState.SetBool( KEY + "Render", false ); Begin(); }
    public static void RunActions() { SessionState.SetBool( KEY + "Actions", true ); SessionState.SetBool( KEY + "Render", false ); Begin(); }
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
    static void Click( RectTransform rect, Transform expected )
    {
        Canvas.ForceUpdateCanvases();
        var data = new UnityEngine.EventSystems.PointerEventData( UnityEngine.EventSystems.EventSystem.current );
        data.position = RectTransformUtility.WorldToScreenPoint( null, rect.TransformPoint( rect.rect.center ) );
        var hits = new List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll( data, hits );
        string diagnostic = " point=" + data.position + " hits=" + string.Join( ",", hits.ConvertAll( hit => hit.gameObject.name ) );
        Check( hits.Count > 0 && hits[ 0 ].gameObject.transform.IsChildOf( expected ), "Pointer targets " + expected.name + diagnostic );
        var handled = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy( hits[ 0 ].gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler );
        Check( handled != null, "Pointer click dispatched to " + handled?.name );
    }
    static void ClickButton( Button button )
    {
        if( SessionState.GetBool( KEY + "Render", false ) ) button.onClick.Invoke();
        else Click( ( RectTransform ) button.transform, button.transform );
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
            if( phase == 20 )
            {
                if( BackendManager.Ins.IsSaving ) return;
                var user = UserManager.Ins;
                var backend = BackendManager.Ins;
                savedUser = user.userInfo;
                savedEquip = user.equipInfo;
                actionStore = JsonManager.Ins.GetJson<StoreData>().Find( item => item.storeType == ( int ) EStoreType.Equipment && item.sellCost > 0 && item.sellCost < int.MaxValue / 4 );
                Check( actionStore != null, "Weapon chart fixture found" );
                savedLoaded = new HashSet<EGameData>( Field<HashSet<EGameData>>( backend, "loadedGameData" ) );
                savedSaveRequest = Field<bool>( backend, "saveRequested" );
                Field<HashSet<EGameData>>( backend, "loadedGameData" ).Clear();
                actionFixture = true;
                user.userInfo = CloneUtil.DeepClone( savedUser );
                user.equipInfo = CloneUtil.DeepClone( savedEquip );
                user.equipInfo.WeaponLevelData.Remove( "D" + actionStore.targetId );
                user.equipInfo.EquipWeapon = 0;
                actionGold = actionStore.sellCost * 3;
                actionEnchant = actionStore.sellCost * 3;
                user.userInfo.gold = actionGold;
                user.userInfo.enchant = actionEnchant;
                Check( !backend.IsGameDataReady && !Field<bool>( backend, "saveInProgress" ), "Server writes blocked before changing copied models" );
                ui.OnClickStore();
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 21 );
                return;
            }
            if( phase == 21 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var shop = UnityEngine.Object.FindObjectOfType<PopupBoxShop>();
                foreach( var content in shop.GetComponentsInChildren<ShopItemContent>() )
                    if( Field<StoreData>( content, "storeData" ).targetId == actionStore.targetId ) actionContent = content;
                Check( actionContent != null, "Actual weapon purchase card available" );
                var buy = Field<Button>( actionContent, "btBuy" );
                Check( buy.interactable, "Unowned affordable weapon buy button enabled" );
                ClickButton( buy );
                Check( UserManager.Ins.equipInfo.TryGetWeaponLevel( actionStore.targetId, out int level ) && level == 0, "Buy pointer grants exactly one weapon in copied model" );
                Check( UserManager.Ins.userInfo.gold == actionGold - actionStore.sellCost && !buy.interactable, "Buy charges exact gold and disables duplicate purchase" );
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 22 );
                return;
            }
            if( phase == 22 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                Click( ( RectTransform ) actionContent.transform, actionContent.transform );
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 23 );
                return;
            }
            if( phase == 23 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var detail = UnityEngine.Object.FindObjectOfType<PopupBoxItemInfo>();
                var upgrade = Field<Button>( detail, "btUpgrade" );
                Check( upgrade.interactable, "Upgrade button enabled with enough enchant material" );
                ClickButton( upgrade );
                Check( UserManager.Ins.equipInfo.TryGetWeaponLevel( actionStore.targetId, out int level ) && level == 1, "Upgrade pointer raises weapon exactly one level" );
                Check( UserManager.Ins.userInfo.enchant == actionEnchant - actionStore.sellCost && UserManager.Ins.userInfo.gold == actionGold - actionStore.sellCost, "Upgrade consumes enchant material and preserves gold" );
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 24 );
                return;
            }
            if( phase == 24 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var detail = UnityEngine.Object.FindObjectOfType<PopupBoxItemInfo>();
                var equip = Field<Button>( detail, "btEquip" );
                Check( equip.gameObject.activeInHierarchy && equip.interactable, "Equip action available for purchased weapon" );
                ClickButton( equip );
                Check( UserManager.Ins.equipInfo.EquipWeapon == actionStore.targetId && Field<GameObject>( detail, "objEquipped" ).activeSelf && !equip.gameObject.activeSelf, "Equip pointer updates model badge and action visibility" );
                UserManager.Ins.userInfo.enchant = 0;
                var shop = UnityEngine.Object.FindObjectOfType<PopupBoxShop>();
                Call( shop, "ShowItemInfo", actionStore, Field<ItemDataTable>( actionContent, "itemTable" ), Field<Image>( actionContent, "imgIcon" ).sprite );
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 25 );
                return;
            }
            if( phase == 25 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var detail = UnityEngine.Object.FindObjectOfType<PopupBoxItemInfo>();
                var upgrade = Field<Button>( detail, "btUpgrade" );
                Check( !upgrade.interactable, "Insufficient material disables upgrade button" );
                ClickButton( upgrade );
                Check( UserManager.Ins.equipInfo.TryGetWeaponLevel( actionStore.targetId, out int level ) && level == 1 && UserManager.Ins.userInfo.enchant == 0, "Disabled upgrade pointer cannot mutate weapon or material" );
                detail.OnClickClose();
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 26 );
                return;
            }
            if( phase == 26 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var buy = Field<Button>( actionContent, "btBuy" );
                Check( !buy.interactable, "Owned weapon buy remains disabled" );
                ClickButton( buy );
                Check( UserManager.Ins.userInfo.gold == actionGold - actionStore.sellCost, "Disabled duplicate buy pointer cannot charge again" );
                Check( !BackendManager.Ins.IsGameDataReady && !Field<bool>( BackendManager.Ins, "saveInProgress" ), "No temporary purchase upgrade equip was sent to server" );
                RestoreActions();
                Check( ReferenceEquals( UserManager.Ins.userInfo, savedUser ) && ReferenceEquals( UserManager.Ins.equipInfo, savedEquip ) && BackendManager.Ins.IsGameDataReady, "Original user models and server readiness restored" );
                Check( exceptions == 0, "No runtime exceptions in purchase upgrade equip pointer checks" );
                Finish( true );
                return;
            }
            if( phase == 0 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || !Field<bool>( login, "isInitDone" ) ) return;
                Check( Field<Button>( login, "btAuthGuest" ).GetComponentInChildren<TMP_Text>().text == UserManager.Ins.GetString( StringID.GUEST_LOGIN ), "Login guest button uses persisted English" );
                foreach( var root in login.gameObject.scene.GetRootGameObjects() ) { CheckLocalized( root ); }
                ClickButton( Field<Button>( login, "btAuthGuest" ) );
                SessionState.SetInt( KEY + "Phase", 1 );
                return;
            }
            if( phase == 1 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" ) return;
                if( ++frame < 8 ) return;
                Check( BackendManager.Ins.IsGameDataReady, "Real server game tables loaded" );
                Time.timeScale = 0;
                typeof( UserManager ).GetField( "applicationPaused", BindingFlags.Instance | BindingFlags.NonPublic ).SetValue( UserManager.Ins, true );
                original = ( ELanguage ) SessionState.GetInt( KEY + "Original", 0 );
                ui = UnityEngine.Object.FindObjectOfType<UIManager>();
                if( SessionState.GetBool( KEY + "Actions", false ) ) { SessionState.SetInt( KEY + "Phase", 20 ); return; }
                ui.OnClickSetting();
                setting = UnityEngine.Object.FindObjectOfType<PopupBoxSetting>();
                language = 0;
                SessionState.SetInt( KEY + "Phase", 2 );
                return;
            }
            if( phase == 2 )
            {
                ui.OnClickSetting();
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 15 );
                return;
            }
            if( phase == 15 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                ui.OnClickSetting();
                setting.ReflashTap( SettingType.Settings );
                var settingsTap = Field<List<PopupBoxSetting.SettingTap>>( setting, "settingTaps" ).Find( tap => tap.settingType == SettingType.Settings );
                var mute = settingsTap.rectContent.Find( "배경음/Mute" ).GetComponent<Button>();
                originalBgmMute = PlayerPrefs.GetInt( "Settings.BgmVolume.Muted", 0 );
                mute.onClick.Invoke();
                ClickButton( GameObject.Find( "Language" + ( ELanguage ) language ).GetComponent<Button>() );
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
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 4 );
                return;
            }
            if( phase == 4 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var shop = UnityEngine.Object.FindObjectOfType<PopupBoxShop>();
                Check( shop.transform.GetSiblingIndex() == shop.transform.parent.childCount - 1, "Shop opens above bottom panel and all SafeArea siblings" );
                CheckShopBlocksHud( shop );
                foreach( EStoreType type in Enum.GetValues( typeof( EStoreType ) ) )
                {
                    Field<PopupBoxItemInfo>( shop, "itemInfoPrefab" ).OnClickClose();
                    var selectedTab = Field<List<PopupBoxStoreTap>>( shop, "storeTaps" ).Find( tap => tap.storeType == type );
                    ClickButton( selectedTab.btOff );
                    int nativeCardClicks = 0;
                    Canvas.ForceUpdateCanvases();
                    Check( selectedTab.btOn.activeSelf, "Actual shop category tab selected " + type );
                    var normalImage = selectedTab.btOff.GetComponent<Image>();
                    var selectedImage = selectedTab.btOn.GetComponent<Image>();
                    Check( normalImage.sprite != null && normalImage.sprite.name.StartsWith( "tab_shop_" ) && normalImage.sprite.name.EndsWith( "_normal" ), "Imported shop normal sprite " + type );
                    Check( selectedImage.sprite != null && selectedImage.sprite.name.StartsWith( "tab_shop_" ) && selectedImage.sprite.name.EndsWith( "_selected" ), "Imported shop selected sprite " + type );
                    foreach( var label in selectedTab.btOn.GetComponentsInChildren<TMP_Text>() ) Check( label.textInfo.lineCount <= 1 && !label.isTextOverflowing, "Shop tab label fits " + type + "/" + language );
                    if( SessionState.GetBool( KEY + "Render", false ) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null ) Capture( "shop-tab-" + type + "-" + ( ELanguage ) language );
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
                        if( nativeCardClicks++ == 0 && !SessionState.GetBool( KEY + "Render", false ) ) Click( ( RectTransform ) content.transform, content.transform );
                        else content.OnPointerClick( new UnityEngine.EventSystems.PointerEventData( UnityEngine.EventSystems.EventSystem.current ) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left } );
                        var detail = UnityEngine.Object.FindObjectOfType<PopupBoxItemInfo>();
                        Check( detail.transform.parent == shop.transform.parent && detail.transform.GetSiblingIndex() > shop.transform.GetSiblingIndex(), "Item detail opens above shop" );
                        if( SessionState.GetBool( KEY + "Render", false ) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null && item.itemId == 50000 ) Capture( "detail-" + ( ELanguage ) language );
                        CheckLocalized( detail.gameObject );
                        CheckNoKorean( detail.gameObject );
                    }
                }
                Field<PopupBoxItemInfo>( shop, "itemInfoPrefab" ).OnClickClose();
                if( SessionState.GetBool( KEY + "Render", false ) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null ) Capture( "shop-" + ( ELanguage ) language );
                ClickButton( shop.transform.Find( "Base/Close" ).GetComponent<Button>() );
                Check( !shop.gameObject.activeSelf, "Shop close button action closes panel" );
                Check( !Field<PopupBoxItemInfo>( shop, "itemInfoPrefab" ).gameObject.activeSelf, "Closing shop also closes item detail" );
                ui.OnClickStore();
                waitUntilFrame = Time.frameCount + 2;
                SessionState.SetInt( KEY + "Phase", 5 );
                return;
            }
            if( phase == 5 )
            {
                if( Time.frameCount < waitUntilFrame ) return;
                var shop = UnityEngine.Object.FindObjectOfType<PopupBoxShop>();
                Check( shop.transform.GetSiblingIndex() == shop.transform.parent.childCount - 1, "Reopened shop remains above bottom panel" );
                CheckShopBlocksHud( shop );
                ClickButton( shop.transform.Find( "Base/Close" ).GetComponent<Button>() );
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
    static void RestoreActions()
    {
        if( !actionFixture ) return;
        UserManager.Ins.userInfo = savedUser;
        UserManager.Ins.equipInfo = savedEquip;
        var backend = BackendManager.Ins;
        backend.GetType().GetField( "saveRequested", BindingFlags.Instance | BindingFlags.NonPublic ).SetValue( backend, savedSaveRequest );
        var loaded = Field<HashSet<EGameData>>( backend, "loadedGameData" );
        loaded.Clear();
        foreach( var table in savedLoaded ) loaded.Add( table );
        actionFixture = false;
        ui.OnClickTown();
        UserManager.Ins.OnResources.OnNext( true );
    }
    static void Finish( bool pass )
    {
        RestoreActions();
        if( UserManager.Ins != null ) UserManager.Ins.SetLanguage( ( ELanguage ) SessionState.GetInt( KEY + "Original", 0 ) );
        Directory.CreateDirectory( "QualityResults" );
        File.WriteAllLines( SessionState.GetBool( KEY + "Actions", false ) ? "QualityResults/ui-action-pointers.txt" : SessionState.GetBool( KEY + "Render", false ) ? "QualityResults/ui-language-render.txt" : "QualityResults/ui-language-play.txt", results );
        Debug.Log( "[PM_UI_LANGUAGE] " + ( pass ? "PASS" : "FAIL" ) + " records=" + results.Count );
        Time.timeScale = 1;
        SessionState.SetInt( KEY + "Exit", pass ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }
}

```
