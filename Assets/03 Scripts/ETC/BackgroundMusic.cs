using UnityEngine;

[RequireComponent( typeof( AudioSource ) )]
public class BackgroundMusic : MonoBehaviour
{
    public const string VOLUME_KEY = "Settings.BgmVolume";
    static BackgroundMusic instance;

    [Header( "배경음" )]
    [SerializeField]
    AudioClip bgmClip;

    AudioSource audioSource;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Init()
    {
        instance = null;
    }

    private void Awake()
    {
        if( instance != null && instance != this )
        {
            Destroy( gameObject );
            return;
        }

        instance = this;
        DontDestroyOnLoad( gameObject );
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.clip = bgmClip;
        ReflashVolume();

        if( bgmClip == null )
        {
            Debug.LogError( "BackgroundMusic 배경음이 연결되지 않았습니다." );
            return;
        }

        audioSource.Play();
    }

    public static void ReflashVolume()
    {
        if( instance == null || instance.audioSource == null )
            return;

        instance.audioSource.volume = Mathf.Clamp01( PlayerPrefs.GetFloat( VOLUME_KEY, 1f ) );
        instance.audioSource.mute = PlayerPrefs.GetInt( VOLUME_KEY + ".Muted", 0 ) != 0;
    }

    private void OnDestroy()
    {
        if( instance == this )
            instance = null;
    }
}
