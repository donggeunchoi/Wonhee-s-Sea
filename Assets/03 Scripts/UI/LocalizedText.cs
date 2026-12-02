using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

public class LocalizedText : MonoBehaviour
{
    static TMP_FontAsset fallbackFont;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.BeforeSceneLoad )]
    static void InitFallbackFont()
    {
        var fallbackFonts = TMP_Settings.fallbackFontAssets;
        if( fallbackFonts == null )
            return;

        for( int i = fallbackFonts.Count - 1; i >= 0; i-- )
        {
            var currentFont = fallbackFonts[ i ];
            if( currentFont == null || currentFont.name == "LocalizationCJK Runtime Fallback" && currentFont.material == null )
                fallbackFonts.RemoveAt( i );
        }

        var sourceFont = Resources.Load<Font>( "Fonts/LocalizationCJK" );
        if( sourceFont == null )
        {
            Debug.LogError( "다국어 폰트를 찾을 수 없습니다. Path: Fonts/LocalizationCJK" );
            return;
        }

        if( fallbackFont == null || fallbackFont.material == null )
        {
            fallbackFont = TMP_FontAsset.CreateFontAsset( sourceFont );
            if( fallbackFont == null )
                return;

            fallbackFont.name = "LocalizationCJK Runtime Fallback";
            fallbackFont.hideFlags = HideFlags.DontSave;
            fallbackFont.material.hideFlags = HideFlags.DontSave;
            foreach( var texture in fallbackFont.atlasTextures )
            {
                if( texture != null )
                    texture.hideFlags = HideFlags.DontSave;
            }
        }

        if( fallbackFonts.Contains( fallbackFont ) == false )
            fallbackFonts.Add( fallbackFont );

        Application.quitting -= RemoveFallbackFont;
        Application.quitting += RemoveFallbackFont;
    }

    static void RemoveFallbackFont()
    {
        TMP_Settings.fallbackFontAssets?.Remove( fallbackFont );
        Application.quitting -= RemoveFallbackFont;
    }

    [SerializeField]
    int stringID;

    TMP_Text txTMP;
    Text txLegacy;

    private void Awake()
    {
        txTMP = GetComponent<TMP_Text>();
        txLegacy = GetComponent<Text>();
        string original = txTMP != null ? txTMP.text : txLegacy != null ? txLegacy.text : null;
        int overrideID = StringID.FindID( original );
        if( stringID <= 0 && overrideID > 0 )
            stringID = overrideID;
    }

    private void Start()
    {
        if( UserManager.Ins != null )
            UserManager.Ins.OnLanguageChanged.Subscribe( _ => ReflashData() ).AddTo( this );

        ReflashData();
    }

    private void OnEnable()
    {
        ReflashData();
    }

    public void InitData( int id )
    {
        stringID = id;
        ReflashData();
    }

    void ReflashData()
    {
        if( stringID <= 0 )
            return;

        string value = UserManager.Ins != null ? UserManager.Ins.GetString( stringID ) : StringID.GetDefault( stringID );
        if( txTMP != null )
            txTMP.text = value;
        if( txLegacy != null )
            txLegacy.text = value;
    }
}
