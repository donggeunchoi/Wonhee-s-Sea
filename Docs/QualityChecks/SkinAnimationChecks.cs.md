# SkinAnimationChecks.cs

원본 파일 `Docs/QualityChecks/SkinAnimationChecks.cs.txt`

원본 SHA256 `CE143DF1DD425FE7AE286A89F727592006C2C019355FEAB7BB2FD01A7116875F`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BackEnd.BackndNewtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UniRx;
using TMPro;

[InitializeOnLoad]
public static class SkinAnimationChecks
{
    const string KEY = "SkinAnimationChecks";
    const string LOG = "QualityResults/skin-animation.txt";
    static double deadline;
    static int exceptions;
    static PEquipInfo originalEquip;
    static PEquipInfo originalSnapshot;
    static bool originalLogin;
    static bool originalSaveRequested;

    static SkinAnimationChecks()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        Application.logMessageReceived += ( message, trace, type ) =>
        {
            if( SessionState.GetBool( KEY, false ) && ( type == LogType.Exception || type == LogType.Error ) )
            {
                exceptions++;
                File.AppendAllText( LOG, "ERROR " + message + "\n" );
            }
        };
    }

    public static void Run()
    {
        Directory.CreateDirectory( "QualityResults" );
        File.WriteAllText( LOG, "Unity isolated model / real Animator / real shop detail button verification\n" );
        SessionState.SetBool( KEY, true );
        SessionState.SetInt( KEY + "Phase", 0 );
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }

    static void Check( bool valid, string message )
    {
        if( valid == false )
            throw new Exception( message );
        File.AppendAllText( LOG, "PASS " + message + "\n" );
    }

    static FieldInfo FindField( Type type, string name )
    {
        while( type != null )
        {
            var field = type.GetField( name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance );
            if( field != null ) return field;
            type = type.BaseType;
        }
        throw new Exception( "Field missing: " + name );
    }

    static void Set( object owner, string name, object value ) => FindField( owner.GetType(), name ).SetValue( owner, value );
    static T Get<T>( object owner, string name ) => ( T ) FindField( owner.GetType(), name ).GetValue( owner );

    static void Tick()
    {
        if( SessionState.GetBool( KEY, false ) == false || EditorApplication.isCompiling ) return;
        int phase = SessionState.GetInt( KEY + "Phase", 0 );
        if( phase == 99 && EditorApplication.isPlaying == false )
        {
            SessionState.SetBool( KEY, false );
            EditorApplication.Exit( SessionState.GetInt( KEY + "Exit", 1 ) );
            return;
        }
        if( EditorApplication.isPlaying == false ) return;
        try
        {
            if( phase == 0 )
            {
                if( EditorApplication.timeSinceStartup > deadline ) throw new Exception( "Login initialization timeout" );
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || Get<bool>( login, "isInitDone" ) == false ) return;
                Get<Button>( login, "btAuthGuest" ).onClick.Invoke();
                SessionState.SetInt( KEY + "Phase", 10 );
                return;
            }
            if( phase == 10 )
            {
                if( EditorApplication.timeSinceStartup > deadline ) throw new Exception( "Town login timeout" );
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" ) return;
                Check( BackendManager.Ins.IsBackendLoggedIn && BackendManager.Ins.IsGameDataReady, "Actual login and town scene ready" );
                var user = UserManager.Ins;
                originalEquip = user.equipInfo;
                originalSnapshot = Get<PEquipInfo>( BackendManager.Ins, "equipInfo" );
                originalLogin = BackendManager.Ins.IsBackendLoggedIn;
                originalSaveRequested = Get<bool>( BackendManager.Ins, "saveRequested" );
                Set( BackendManager.Ins, "<IsBackendLoggedIn>k__BackingField", false );
                BackendManager.Ins.enabled = false;
                user.enabled = false;
                user.equipInfo = new PEquipInfo();
                var obj = new GameObject( "SkinTestPlayer" );
                var renderer = obj.AddComponent<SpriteRenderer>();
                var animator = obj.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>( "Assets/04 Animations/Characters/Player/Player_T.controller" );
                var animation = obj.AddComponent<TownPlayerAnimation>();
                Set( animation, "_anim", animator );
                Set( animation, "_sr", renderer );
                SessionState.SetInt( KEY + "Phase", 1 );
                return;
            }
            if( phase != 1 ) return;
            if( EditorApplication.timeSinceStartup > deadline ) throw new Exception( "Timeout" );
            var userManager = UserManager.Ins;
            var player = GameObject.Find( "SkinTestPlayer" ).GetComponent<TownPlayerAnimation>();
            var anim = player.GetComponent<Animator>();
            var sr = player.GetComponent<SpriteRenderer>();
            Check( userManager.TryEquipSkin( 80002 ) == false, "Unowned skin rejected" );
            userManager.equipInfo.SkinEquipData.Add( 99999 );
            Check( userManager.TryEquipSkin( 99999 ) == false, "Owned skin with missing animation rejected" );
            int events = 0;
            var subscription = userManager.OnSkinEquipChanged.Subscribe( _ => events++ );
            var states = new[] { "Player_T_Town_Idle", "Player_T_Town_Move_Down", "Player_T_Town_Move_Up", "Player_T_Town_Move_Side" };
            var directions = new[] { Vector2.zero, Vector2.down, Vector2.up, Vector2.right };
            var names = new[] { "Idle", "Down", "Up", "Side" };
            for( int skinID = 80002; skinID <= 80020; skinID++ )
            {
                userManager.equipInfo.SkinEquipData.Add( skinID );
                Check( userManager.TryEquipSkin( skinID ), "Equip " + skinID );
                foreach( var townPlayer in UnityEngine.Object.FindObjectsOfType<TownPlayerAnimation>() )
                    Check( Get<Animator>( townPlayer, "_anim" ).runtimeAnimatorController.name == "SK_" + skinID + "_Town", "Live town player receives skin event " + skinID );
                Check( anim.runtimeAnimatorController.name == "SK_" + skinID + "_Town", "Controller applied immediately " + skinID );
                Check( userManager.TryEquipSkin( skinID ) == false, "Duplicate equip rejected " + skinID );
                for( int i = 0; i < states.Length; i++ )
                {
                    player.ApplyMovement( directions[ i ] );
                    anim.Update( 0.02f );
                    Check( anim.GetCurrentAnimatorStateInfo( 0 ).IsName( states[ i ] ), "Movement selects state " + skinID + " " + names[ i ] );
                    anim.Play( states[ i ], 0, 0 );
                    anim.Update( 0 );
                    Sprite first = sr.sprite;
                    Check( first != null && first.name == names[ i ] + "_01" && AssetDatabase.GetAssetPath( first ).Contains( "SK_" + skinID + "_Town.png" ), "Correct first frame " + skinID + " " + names[ i ] );
                    anim.Update( i == 0 ? 0.51f : 0.43f );
                    Check( sr.sprite != null && sr.sprite.name == names[ i ] + "_02" && sr.sprite != first, "Animation advances " + skinID + " " + names[ i ] );
                }
                player.ApplyMovement( Vector2.left );
                Check( sr.flipX && anim.GetInteger( "moveDir" ) == 1 && anim.GetBool( "isMove" ), "Left flip and movement parameters " + skinID );
                player.ApplyMovement( Vector2.up );
                Check( !sr.flipX, "Vertical movement clears side flip " + skinID );
                player.ApplyMovement( Vector2.left );
                player.ApplyMovement( Vector2.zero );
                Check( !sr.flipX && !anim.GetBool( "isMove" ), "Idle clears side flip and stops movement " + skinID );
            }
            Check( events == 19, "One event per successful equip only" );
            subscription.Dispose();
            File.AppendAllText( LOG, "DIAGNOSTIC equipment serializer: " + JsonConvert.SerializeObject( userManager.equipInfo ) + "\n" );
            File.AppendAllText( LOG, "DIAGNOSTIC equipment Param: " + userManager.equipInfo.FormatJsonData().GetJson() + "\n" );
            var saved = CloneUtil.DeepClone( userManager.equipInfo );
            Check( saved.EquipSKin == 80020 && saved.IsDifferent( userManager.equipInfo ) == false, "Clone preserves equipped skin" );
            saved.EquipSKin = 0;
            Check( saved.IsDifferent( userManager.equipInfo ), "Skin-only change is dirty for existing save flow" );
            var json = userManager.equipInfo.FormatJsonData().GetJson();
            Check( json.Contains( "EquipSKin" ), "Backend Param includes EquipSKin" );
            var restored = Newtonsoft.Json.JsonConvert.DeserializeObject<PEquipInfo>( json );
            Check( restored.EquipSKin == 80020, "Saved Param JSON restores equipped skin" );
            typeof( BackendManager ).GetMethod( "ApplyLoadedData", BindingFlags.Instance | BindingFlags.NonPublic ).Invoke( BackendManager.Ins, new object[] { EGameData.EquipInfo, LitJson.JsonMapper.ToObject( json ) } );
            Check( userManager.equipInfo.EquipSKin == 80020 && userManager.equipInfo.SkinEquipData.Count == 20, "Actual Backend load restores equipped skin and complete ownership list" );
            Check( Get<PEquipInfo>( BackendManager.Ins, "equipInfo" ).IsDifferent( userManager.equipInfo ) == false, "Backend load snapshot matches equipment" );
            Check( JsonConvert.DeserializeObject<PEquipInfo>( "{}" ).EquipSKin == 0, "Legacy save defaults to base skin" );
            Check( userManager.TryEquipSkin( 0 ), "Unequip succeeds" );
            Check( !( anim.runtimeAnimatorController is AnimatorOverrideController ), "Base controller restored" );
            userManager.equipInfo.SkinEquipData.Add( 80001 );
            Check( userManager.TryEquipSkin( 80001 ) && !( anim.runtimeAnimatorController is AnimatorOverrideController ), "Skin 1 keeps original animations" );
            userManager.equipInfo = restored;
            player.gameObject.SetActive( false );
            player.gameObject.SetActive( true );
            Check( anim.runtimeAnimatorController.name == "SK_80020_Town", "Re-enable applies loaded skin" );

            var popup = UnityEngine.Object.Instantiate( AssetDatabase.LoadAssetAtPath<GameObject>( "Assets/05 Prefabs/UI/PopupBoxItemInfo.prefab" ) ).GetComponent<PopupBoxItemInfo>();
            var shopObject = new GameObject( "SkinTestShop" );
            shopObject.SetActive( false );
            var shop = shopObject.AddComponent<PopupBoxShop>();
            Set( shop, "itemInfoPrefab", popup );
            var show = typeof( PopupBoxShop ).GetMethod( "ShowItemInfo", BindingFlags.NonPublic | BindingFlags.Instance );
            var store = new StoreData() { targetId = 80002, storeType = ( int ) EStoreType.Skin };
            var item = new ItemDataTable() { itemId = 80002, itemType1 = ( int ) EItemType.Skin, name = "스킨2" };
            show.Invoke( shop, new object[] { store, item, sr.sprite } );
            var equipButton = Get<Button>( popup, "btEquip" );
            var unequipButton = Get<Button>( popup, "btUnequip" );
            Check( equipButton.gameObject.activeSelf && equipButton.interactable, "Owned skin detail exposes equip button" );
            equipButton.onClick.Invoke();
            Check( userManager.equipInfo.EquipSKin == 80002 && anim.runtimeAnimatorController.name == "SK_80002_Town", "Real shop button equips and updates player" );
            foreach( var townPlayer in UnityEngine.Object.FindObjectsOfType<TownPlayerAnimation>() )
            {
                if( townPlayer == player ) continue;
                var movement = townPlayer.GetComponent<PlayerMovement>();
                var input = townPlayer.GetComponent<PlayerInputHandler>();
                var body = townPlayer.GetComponent<Rigidbody2D>();
                bool suppressed = Get<bool>( movement, "_movementSuppressed" );
                movement.SetMovementSuppressed( false );
                foreach( Vector2 direction in new[] { Vector2.down, Vector2.up, Vector2.right, Vector2.left } )
                {
                    body.velocity = Vector2.zero;
                    Set( input, "<Move>k__BackingField", direction );
                    typeof( PlayerMovement ).GetMethod( "FixedUpdate", BindingFlags.NonPublic | BindingFlags.Instance ).Invoke( movement, null );
                    var liveAnimator = Get<Animator>( townPlayer, "_anim" );
                    liveAnimator.Update( 0.03f );
                    Check( Vector2.Dot( body.velocity, direction ) > 0 && Get<SpriteRenderer>( townPlayer, "_sr" ).sprite.texture.name == "SK_80002_Town", "Actual player FixedUpdate moves and animates skin " + direction );
                }
                Set( input, "<Move>k__BackingField", Vector2.zero );
                body.velocity = Vector2.zero;
                movement.SetMovementSuppressed( suppressed );
            }
            Check( unequipButton.gameObject.activeSelf && !equipButton.gameObject.activeSelf, "Detail switches to unequip button" );
            unequipButton.onClick.Invoke();
            Check( userManager.equipInfo.EquipSKin == 0 && !( anim.runtimeAnimatorController is AnimatorOverrideController ), "Real shop unequip restores base player" );
            Check( BackendManager.Ins.IsBackendLoggedIn == false, "Server writes blocked while testing isolated equipment" );

            var liveShop = Array.Find( UnityEngine.Object.FindObjectsOfType<PopupBoxShop>( true ), s => s != shop );
            Check( liveShop != null, "Actual scene shop found for screenshots" );
            player.gameObject.SetActive( false );
            liveShop.gameObject.SetActive( true );
            typeof( PopupBoxShop ).GetMethod( "InitData", BindingFlags.NonPublic | BindingFlags.Instance ).Invoke( liveShop, new object[] { EStoreType.Skin } );
            show.Invoke( liveShop, new object[] { store, item, Resources.Load<Sprite>( "Art/Skin/SK_80002" ) } );
            var livePopup = Get<PopupBoxItemInfo>( liveShop, "itemInfoPrefab" );
            Get<Button>( livePopup, "btEquip" ).onClick.Invoke();
            Check( userManager.equipInfo.EquipSKin == 80002 && Get<Button>( livePopup, "btUnequip" ).gameObject.activeSelf, "Actual scene shop detail equips skin" );
            CaptureUI( "skin-02-equipped-detail" );
            livePopup.OnClickClose();
            liveShop.OnClickClose();
            var livePlayerForCapture = Array.Find( UnityEngine.Object.FindObjectsOfType<TownPlayerAnimation>(), p => p != player );
            Check( livePlayerForCapture != null, "Actual scene player found for screenshots" );
            Vector3 originalPlayerPosition = livePlayerForCapture.transform.position;
            livePlayerForCapture.transform.position += Vector3.left * 1.5f;
            var liveAnimForCapture = Get<Animator>( livePlayerForCapture, "_anim" );
            livePlayerForCapture.ApplyMovement( Vector2.right );
            liveAnimForCapture.Play( states[ 3 ], 0, 0 );
            liveAnimForCapture.Update( 0 );
            CaptureWorld( "skin-02-walk-side-01", livePlayerForCapture );
            liveAnimForCapture.Update( 0.43f );
            CaptureWorld( "skin-02-walk-side-02", livePlayerForCapture );
            livePlayerForCapture.ApplyMovement( Vector2.down );
            liveAnimForCapture.Play( states[ 1 ], 0, 0 );
            liveAnimForCapture.Update( 0 );
            CaptureWorld( "skin-02-walk-down", livePlayerForCapture );
            livePlayerForCapture.ApplyMovement( Vector2.up );
            liveAnimForCapture.Play( states[ 2 ], 0, 0 );
            liveAnimForCapture.Update( 0 );
            CaptureWorld( "skin-02-walk-up", livePlayerForCapture );
            liveShop.gameObject.SetActive( true );
            show.Invoke( liveShop, new object[] { store, item, Resources.Load<Sprite>( "Art/Skin/SK_80002" ) } );
            Get<Button>( livePopup, "btUnequip" ).onClick.Invoke();
            Check( userManager.equipInfo.EquipSKin == 0, "Actual scene shop detail unequips skin" );
            livePopup.OnClickClose();
            liveShop.OnClickClose();
            livePlayerForCapture.ApplyMovement( Vector2.zero );
            liveAnimForCapture.Play( states[ 0 ], 0, 0 );
            liveAnimForCapture.Update( 0 );
            CaptureWorld( "skin-default-unequipped", livePlayerForCapture );
            livePlayerForCapture.transform.position = originalPlayerPosition;

            var camera = new GameObject( "SkinRenderCamera" ).AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10;
            camera.transform.position = new Vector3( 0, 0, -10 );
            camera.backgroundColor = new Color( 0.93f, 0.89f, 0.79f );
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.cullingMask = 1 << 31;
            for( int skinID = 80002; skinID <= 80020; skinID++ )
            {
                var sprite = Array.Find( Resources.LoadAll<Sprite>( "SkinAnimations/SK_" + skinID + "_Town" ), s => s.name == "Side_01" );
                var tile = new GameObject( "Skin_" + skinID ).AddComponent<SpriteRenderer>();
                tile.gameObject.layer = 31;
                tile.sprite = sprite;
                int index = skinID - 80002;
                tile.transform.position = new Vector3( ( index % 5 - 2 ) * 3.6f, 6 - index / 5 * 4.2f, 0 );
            }
            player.gameObject.SetActive( false );
            popup.gameObject.SetActive( false );
            var target = new RenderTexture( 1500, 1500, 24 );
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D( 1500, 1500, TextureFormat.RGB24, false );
            image.ReadPixels( new Rect( 0, 0, 1500, 1500 ), 0, 0 );
            image.Apply();
            File.WriteAllBytes( "QualityResults/skin-town-render.png", image.EncodeToPNG() );
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate( image );
            UnityEngine.Object.DestroyImmediate( target );
            Check( exceptions == 0, "No Error/NullReferenceException/MissingReferenceException during test" );
            SessionState.SetInt( KEY + "Exit", 0 );
        }
        catch( Exception e )
        {
            File.AppendAllText( LOG, "FAIL " + e + "\n" );
            SessionState.SetInt( KEY + "Exit", 1 );
        }
        if( originalEquip != null && UserManager.Ins != null )
        {
            UserManager.Ins.equipInfo = originalEquip;
            Set( BackendManager.Ins, "equipInfo", originalSnapshot );
            Set( BackendManager.Ins, "saveRequested", originalSaveRequested );
            Set( BackendManager.Ins, "<IsBackendLoggedIn>k__BackingField", originalLogin );
            originalEquip = null;
        }
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }

    static void CaptureWorld( string name, TownPlayerAnimation player )
    {
        var main = Camera.main;
        var obj = new GameObject( "Skin World Capture" );
        var camera = obj.AddComponent<Camera>();
        camera.CopyFrom( main );
        camera.orthographic = true;
        camera.orthographicSize = 2.8f;
        var center = Get<SpriteRenderer>( player, "_sr" ).bounds.center;
        camera.transform.position = new Vector3( center.x, center.y, main.transform.position.z );
        camera.cullingMask &= ~( 1 << 5 );
        var target = new RenderTexture( 900, 900, 24 );
        var previousActive = RenderTexture.active;
        var pixels = new Texture2D( 900, 900, TextureFormat.RGB24, false );
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels( new Rect( 0, 0, 900, 900 ), 0, 0 );
            pixels.Apply();
            Directory.CreateDirectory( "QualityResults/Skin" );
            File.WriteAllBytes( "QualityResults/Skin/" + name + ".png", pixels.EncodeToPNG() );
            Check( true, "Captured actual town player " + name );
        }
        finally
        {
            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate( pixels );
            UnityEngine.Object.DestroyImmediate( target );
            UnityEngine.Object.DestroyImmediate( obj );
        }
    }

    static void CaptureUI( string name )
    {
        var main = Camera.main;
        var target = new RenderTexture( 1080, 1920, 24 );
        var previousTarget = main.targetTexture;
        var previousActive = RenderTexture.active;
        var states = new List<Tuple<Canvas, Vector3, Vector3, Vector2>>();
        var obj = new GameObject( "Skin UI Capture" );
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
            Directory.CreateDirectory( "QualityResults/Skin" );
            File.WriteAllBytes( "QualityResults/Skin/" + name + ".png", pixels.EncodeToPNG() );
            Check( true, "Captured actual scene shop " + name );
        }
        finally
        {
            main.targetTexture = previousTarget;
            camera.targetTexture = null;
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
}

```
