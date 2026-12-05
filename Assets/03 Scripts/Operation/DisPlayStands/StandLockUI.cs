using System;
using System.Collections.Generic;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

public sealed class StandLockUI : MonoBehaviour
{
    private RectTransform panel;
    private Button btUnlock;
    private TextMeshProUGUI txUnlock;
    private TextMeshProUGUI txPrice;
    private UserManager user;
    private Camera sceneCamera;
    private StandData stand;
    private List<StandRecipeInputData> inputs;
    private bool useSecondInput;
    private Action onUnlocked;
    private bool isPurchasing;
    private PlayerInteractStand player;
    private Collider2D[] standColliders;

    internal void Initialize( UserManager user, StandData stand, List<StandRecipeInputData> inputs, bool useSecondInput, Action onUnlocked )
    {
        if( user == null || stand == null )
        {
            Debug.LogError( $"해금할 매대 데이터가 없습니다. Object: {name}", this );
            return;
        }

        this.user = user;
        this.stand = stand;
        this.inputs = inputs;
        this.useSecondInput = useSecondInput;
        this.onUnlocked = onUnlocked;
        player = FindObjectOfType<PlayerInteractStand>();
        standColliders = GetComponentsInChildren<Collider2D>();

        var objLock = new GameObject( "StandLock", typeof( RectTransform ), typeof( Canvas ), typeof( WorldSpaceUIRaycaster ) );
        panel = ( RectTransform ) objLock.transform;
        panel.SetParent( transform, false );
        panel.sizeDelta = new Vector2( 180f, 100f );
        panel.gameObject.SetActive( false );
        var canvas = objLock.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "ForeGround";
        canvas.sortingOrder = 50;
        sceneCamera = Camera.main;
        canvas.worldCamera = sceneCamera;

        var background = objLock.AddComponent<Image>();
        background.color = new Color32( 255, 247, 230, 255 );
        background.raycastTarget = false;
        var outline = objLock.AddComponent<Outline>();
        outline.effectColor = new Color32( 80, 47, 29, 255 );
        outline.effectDistance = new Vector2( 2f, -2f );

        var imgLock = new GameObject( "LockIcon", typeof( RectTransform ) ).AddComponent<Image>();
        imgLock.rectTransform.SetParent( panel, false );
        imgLock.rectTransform.anchoredPosition = new Vector2( -57f, 14f );
        imgLock.rectTransform.sizeDelta = new Vector2( 48f, 56f );
        imgLock.sprite = Resources.Load<Sprite>( "UI/stand_lock" );
        imgLock.preserveAspect = true;
        imgLock.raycastTarget = false;
        if( imgLock.sprite == null )
            Debug.LogError( "매대 잠금 이미지가 없습니다. Path: UI/stand_lock", this );

        txPrice = CreateText( "Price", panel, new Vector2( 23f, 15f ), new Vector2( 112f, 50f ), 19f );
        var objButton = new GameObject( "UnlockButton", typeof( RectTransform ), typeof( Image ), typeof( Button ) );
        var rectButton = ( RectTransform ) objButton.transform;
        rectButton.SetParent( panel, false );
        rectButton.anchoredPosition = new Vector2( 0f, -28f );
        rectButton.sizeDelta = new Vector2( 164f, 34f );
        var imgButton = objButton.GetComponent<Image>();
        imgButton.color = new Color32( 255, 211, 127, 255 );
        btUnlock = objButton.GetComponent<Button>();
        btUnlock.targetGraphic = imgButton;
        btUnlock.onClick.AddListener( OnClickUnlock );
        txUnlock = CreateText( "Label", rectButton, Vector2.zero, new Vector2( 156f, 30f ), 20f );

        user.OnCollectionChanged.Subscribe( _ => ReflashData() ).AddTo( this );
        user.OnResources.Subscribe( _ => ReflashData() ).AddTo( this );
        user.OnLanguageChanged.Subscribe( _ => ReflashData() ).AddTo( this );
        ReflashData();
        LateUpdate();
    }

    private TextMeshProUGUI CreateText( string textName, Transform parent, Vector2 position, Vector2 size, float fontSize )
    {
        var text = new GameObject( textName, typeof( RectTransform ) ).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent( parent, false );
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color32( 80, 47, 29, 255 );
        text.enableAutoSizing = true;
        text.fontSizeMin = 11f;
        text.fontSizeMax = fontSize;
        text.raycastTarget = false;
        return text;
    }

    private void LateUpdate()
    {
        if( panel == null )
            return;

        bool isNear = false;
        if( player != null && standColliders != null )
        {
            foreach( var standCollider in standColliders )
            {
                if( player.IsInInteractionRange( standCollider ) == false )
                    continue;

                isNear = true;
                break;
            }
        }

        bool isVisible = isNear && user != null && stand != null && user.IsStandUnlocked( stand.standId ) == false;
        panel.gameObject.SetActive( isVisible );
        if( isVisible == false )
            return;

        if( sceneCamera == null )
        {
            sceneCamera = Camera.main;
            panel.GetComponent<Canvas>().worldCamera = sceneCamera;
        }
        if( sceneCamera == null )
            return;

        panel.position = transform.position + Vector3.up * 1.2f;
        panel.rotation = sceneCamera.transform.rotation;
        // 매대의 부모 크기와 무관하게 같은 크기의 터치 영역을 유지한다.
        Vector3 parentScale = transform.lossyScale;
        panel.localScale = new Vector3( 0.012f / Mathf.Max( 0.001f, Mathf.Abs( parentScale.x ) ), 0.012f / Mathf.Max( 0.001f, Mathf.Abs( parentScale.y ) ), 0.012f / Mathf.Max( 0.001f, Mathf.Abs( parentScale.z ) ) );
    }

    private void ReflashData()
    {
        if( panel == null || stand == null || user == null )
            return;

        if( user.IsStandUnlocked( stand.standId ) )
        {
            panel.gameObject.SetActive( false );
            var callback = onUnlocked;
            onUnlocked = null;
            callback?.Invoke();
            Destroy( this );
            return;
        }

        txUnlock.text = user.GetString( StringID.UNLOCK_BUTTON );
        txPrice.text = string.Format( "{0}\n{1:#,##0}", user.GetString( StringID.GOLD ), stand.cost );
        btUnlock.interactable = isPurchasing == false && stand.cost >= 0 && user.userInfo != null && user.userInfo.gold >= stand.cost;
    }

    private void OnClickUnlock()
    {
        if( isPurchasing || btUnlock == null || btUnlock.interactable == false )
            return;

        isPurchasing = true;
        user.TryUnlockStand( stand, inputs, useSecondInput );
        isPurchasing = false;
        ReflashData();
    }

    private void OnDestroy()
    {
        if( panel != null )
            Destroy( panel.gameObject );
    }
}
