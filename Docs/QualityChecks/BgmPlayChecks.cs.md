# BgmPlayChecks.cs

원본 파일 `Docs/QualityChecks/BgmPlayChecks.cs.txt`

원본 SHA256 `5720A3D40554841BA13A7F6A378F30B7004765FD8AC787E783081C6E623BC006`

```csharp
using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class BgmPlayChecks
{
    const string KEY = "BgmPlayChecks";
    const string LOG = "QualityResults/bgm-play.txt";
    static double deadline;
    static int exceptions;
    static int sourceID;
    static int samplePosition;
    static double sampleTime;

    static BgmPlayChecks()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        Application.logMessageReceived += ( message, trace, type ) =>
        {
            if( SessionState.GetBool( KEY, false ) && type == LogType.Exception )
            {
                exceptions++;
                File.AppendAllText( LOG, "EXCEPTION " + message + "\n" );
            }
        };
    }

    public static void Configure()
    {
        var scene = EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        var music = UnityEngine.Object.FindObjectOfType<BackgroundMusic>();
        if( music == null )
            music = new GameObject( "BackgroundMusic" ).AddComponent<BackgroundMusic>();
        var serialized = new SerializedObject( music );
        serialized.FindProperty( "bgmClip" ).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>( "Assets/07 Sound/WonheesSea_HarborKitchen.mp3" );
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var source = music.GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        EditorSceneManager.MarkSceneDirty( scene );
        EditorSceneManager.SaveScene( scene );
        Directory.CreateDirectory( "QualityResults" );
        File.WriteAllText( LOG, "Unity 2022.3.62f2 BGM play verification\n" );
        Check( serialized.FindProperty( "bgmClip" ).objectReferenceValue != null, "LoginScene clip reference assigned" );
        foreach( var component in music.GetComponents<Component>() )
        {
            Check( component != null, "BGM component not Missing" );
            var componentData = new SerializedObject( component );
            var property = componentData.GetIterator();
            while( property.NextVisible( true ) )
            {
                if( property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null && property.objectReferenceInstanceIDValue != 0 )
                    throw new Exception( "Missing BGM reference: " + property.propertyPath );
            }
        }
        EditorApplication.Exit( 0 );
    }

    public static void Run()
    {
        SessionState.SetBool( KEY + "HadVolume", PlayerPrefs.HasKey( BackgroundMusic.VOLUME_KEY ) );
        SessionState.SetFloat( KEY + "Volume", PlayerPrefs.GetFloat( BackgroundMusic.VOLUME_KEY, 1f ) );
        SessionState.SetBool( KEY + "HadMute", PlayerPrefs.HasKey( BackgroundMusic.VOLUME_KEY + ".Muted" ) );
        SessionState.SetInt( KEY + "Mute", PlayerPrefs.GetInt( BackgroundMusic.VOLUME_KEY + ".Muted", 0 ) );
        PlayerPrefs.SetFloat( BackgroundMusic.VOLUME_KEY, 0.35f );
        PlayerPrefs.SetInt( BackgroundMusic.VOLUME_KEY + ".Muted", 0 );
        PlayerPrefs.Save();
        SessionState.SetBool( KEY, true );
        SessionState.SetInt( KEY + "Phase", 0 );
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        EditorApplication.isPlaying = true;
    }

    static T Field<T>( object owner, string name )
    {
        return ( T ) owner.GetType().GetField( name, BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( owner );
    }

    static void Check( bool condition, string message )
    {
        if( condition == false )
            throw new Exception( message );
        File.AppendAllText( LOG, "PASS " + message + "\n" );
    }

    static AudioSource GetSource()
    {
        var music = UnityEngine.Object.FindObjectsOfType<BackgroundMusic>();
        Check( music.Length == 1, "Exactly one persistent BGM instance" );
        return music[ 0 ].GetComponent<AudioSource>();
    }

    static void Tick()
    {
        if( SessionState.GetBool( KEY, false ) == false )
            return;
        int phase = SessionState.GetInt( KEY + "Phase", 0 );
        if( phase == 90 && EditorApplication.isPlayingOrWillChangePlaymode == false )
        {
            Restart();
            return;
        }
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
                throw new Exception( "BGM QA timeout phase=" + phase );
            if( phase == 0 )
            {
                var music = UnityEngine.Object.FindObjectOfType<BackgroundMusic>();
                if( music == null || music.GetComponent<AudioSource>().isPlaying == false )
                    return;
                var source = GetSource();
                Check( SceneManager.GetActiveScene().name == "LoginScene", "Music starts in LoginScene before login" );
                Check( source.clip != null && source.loop && source.spatialBlend == 0f, "Assigned clip loops in 2D" );
                Check( Mathf.Approximately( source.volume, 0.35f ) && source.mute == false, "Saved volume applied at startup" );
                sourceID = source.GetInstanceID();
                samplePosition = source.timeSamples;
                sampleTime = EditorApplication.timeSinceStartup;
                UnityEngine.Object.Instantiate( music.gameObject );
                SessionState.SetInt( KEY + "Phase", 1 );
                return;
            }
            if( phase == 1 )
            {
                if( EditorApplication.timeSinceStartup - sampleTime < 1 )
                    return;
                var source = GetSource();
                Check( source.GetInstanceID() == sourceID && source.timeSamples > samplePosition, "Duplicate removed without restarting; playback advances" );
                SessionState.SetInt( KEY + "Phase", 2 );
                return;
            }
            if( phase == 2 )
            {
                var login = UnityEngine.Object.FindObjectOfType<LoginManager>();
                if( login == null || Field<bool>( login, "isInitDone" ) == false )
                    return;
                Field<Button>( login, "btAuthGuest" ).onClick.Invoke();
                SessionState.SetInt( KEY + "Phase", 3 );
                return;
            }
            if( phase == 3 )
            {
                if( SceneManager.GetActiveScene().name != "TownScene_Stage1" )
                    return;
                var source = GetSource();
                Check( source.GetInstanceID() == sourceID && source.isPlaying, "Same AudioSource continues after real login scene transition" );
                var ui = UnityEngine.Object.FindObjectOfType<UIManager>();
                if( ui == null )
                    return;
                ui.OnClickSetting();
                SessionState.SetInt( KEY + "Phase", 4 );
                return;
            }
            if( phase == 4 )
            {
                var source = GetSource();
                var setting = UnityEngine.Object.FindObjectOfType<PopupBoxSetting>();
                if( setting == null )
                    return;
                Slider slider = null;
                Slider sfxSlider = null;
                foreach( var candidate in setting.GetComponentsInChildren<Slider>( true ) )
                {
                    if( candidate.transform.parent.name == "배경음" ) slider = candidate;
                    if( candidate.transform.parent.name == "효과음" ) sfxSlider = candidate;
                }
                Check( slider != null && sfxSlider != null, "Existing BGM and SFX UI sliders available" );
                var mute = slider.transform.parent.Find( "Mute" ).GetComponent<Button>();
                Check( Mathf.Approximately( slider.value, 0.35f ), "Settings slider shows saved startup value" );
                slider.value = 0.23f;
                Check( Mathf.Approximately( source.volume, 0.23f ), "Slider event immediately changes actual BGM volume" );
                mute.onClick.Invoke();
                Check( source.mute && PlayerPrefs.GetInt( BackgroundMusic.VOLUME_KEY + ".Muted" ) == 1 && source.isPlaying, "Mute button silences BGM while preserving playback" );
                slider.value = 0.42f;
                Check( source.mute && Mathf.Approximately( source.volume, 0.42f ), "Volume can change while muted without unmuting" );
                mute.onClick.Invoke();
                Check( source.mute == false && Mathf.Approximately( source.volume, 0.42f ), "Unmute restores selected volume" );
                slider.value = 0f;
                Check( source.volume == 0f, "Zero slider volume silences BGM" );
                slider.value = 1f;
                Check( source.volume == 1f, "Full slider volume reaches maximum" );
                float sfxBefore = sfxSlider.value;
                sfxSlider.value = sfxBefore > 0.5f ? 0.25f : 0.75f;
                Check( source.volume == 1f && source.mute == false, "SFX slider does not change BGM" );
                sfxSlider.value = sfxBefore;
                slider.value = 0.42f;
                mute.onClick.Invoke();
                var originalLanguage = UserManager.Ins.currentLanguage;
                for( int i = 0; i < 4; i++ )
                {
                    UserManager.Ins.SetLanguage( ( ELanguage ) i );
                    Check( mute.GetComponentInChildren<TMP_Text>().text == UserManager.Ins.GetString( StringID.UNMUTE ), "Mute label localized in " + ( ELanguage ) i );
                    Check( source.mute && Mathf.Approximately( source.volume, 0.42f ), "Language refresh preserves actual BGM settings " + i );
                }
                UserManager.Ins.SetLanguage( originalLanguage );
                typeof( PMUILanguageChecks ).GetMethod( "Capture", BindingFlags.Static | BindingFlags.NonPublic ).Invoke( null, new object[] { "bgm-settings" } );
                CloseAndReopen();
                Check( source.mute && Mathf.Approximately( source.volume, 0.42f ), "Close/reopen preserves BGM settings" );
                PlayerPrefs.Save();
                Check( exceptions == 0, "No runtime exceptions during login/settings BGM verification" );
                SessionState.SetInt( KEY + "Phase", 90 );
                EditorApplication.isPlaying = false;
                return;
            }
            if( phase == 91 )
            {
                var music = UnityEngine.Object.FindObjectOfType<BackgroundMusic>();
                if( music == null || music.GetComponent<AudioSource>().isPlaying == false )
                    return;
                var source = GetSource();
                Check( SceneManager.GetActiveScene().name == "LoginScene" && source.mute && Mathf.Approximately( source.volume, 0.42f ), "Second Play login applies persisted volume and mute before playback" );
                Check( exceptions == 0, "No runtime exceptions after second Play startup" );
                Finish( true );
            }
        }
        catch( Exception exception )
        {
            File.AppendAllText( LOG, "FAIL " + exception + "\n" );
            Finish( false );
        }
    }

    static void CloseAndReopen()
    {
        var ui = UnityEngine.Object.FindObjectOfType<UIManager>();
        ui.OnClickCloseSetting();
        ui.OnClickSetting();
    }

    static void Restart()
    {
        if( EditorApplication.isPlayingOrWillChangePlaymode )
        {
            EditorApplication.delayCall += Restart;
            return;
        }
        EditorSceneManager.OpenScene( "Assets/02 Scenes/LoginScene.unity" );
        SessionState.SetInt( KEY + "Phase", 91 );
        EditorApplication.isPlaying = true;
    }

    static void Finish( bool pass )
    {
        if( SessionState.GetBool( KEY + "HadVolume", false ) )
            PlayerPrefs.SetFloat( BackgroundMusic.VOLUME_KEY, SessionState.GetFloat( KEY + "Volume", 1f ) );
        else
            PlayerPrefs.DeleteKey( BackgroundMusic.VOLUME_KEY );
        if( SessionState.GetBool( KEY + "HadMute", false ) )
            PlayerPrefs.SetInt( BackgroundMusic.VOLUME_KEY + ".Muted", SessionState.GetInt( KEY + "Mute", 0 ) );
        else
            PlayerPrefs.DeleteKey( BackgroundMusic.VOLUME_KEY + ".Muted" );
        PlayerPrefs.Save();
        BackgroundMusic.ReflashVolume();
        File.AppendAllText( LOG, pass ? "PASS BGM verification complete; original BGM preferences restored\n" : "FAIL BGM verification; original BGM preferences restored\n" );
        SessionState.SetInt( KEY + "Exit", pass ? 0 : 1 );
        SessionState.SetInt( KEY + "Phase", 99 );
        EditorApplication.isPlaying = false;
    }
}

```
