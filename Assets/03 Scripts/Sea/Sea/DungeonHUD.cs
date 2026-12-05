using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DungeonHUD : MonoBehaviour
{
    [SerializeField] private RectTransform _safeArea;

    [Header("Oxygen")]
    [SerializeField] private PlayerOxygen _oxygen;
    [SerializeField] private TMP_Text _oxygenText;
    [SerializeField] private RectTransform _oxygenFill;

    [Header("Health")]
    [SerializeField] private PlayerStats _stats;
    [SerializeField] private TMP_Text _healthText;
    [SerializeField] private CanvasGroup _damageFlash;

    [Header("Circular Vitals")]
    [SerializeField] private Image _vitalsHealthRing;
    [SerializeField] private RectTransform _vitalsOxygenWater;
    [SerializeField] private TMP_Text _vitalsOxygenText;


    [Header("Depth and Catch")]
    [SerializeField] private DepthCalculator _depth;
    [SerializeField] private TMP_Text _depthText;
    [SerializeField] private PlayerInventory _inventory;
    [SerializeField] private TMP_Text _catchText;

    private struct FishSlot
    {
        public RectTransform Rect;
        public Image Icon;
        public TMP_Text Count;
    }

    private readonly List<FishSlot> _fishSlots = new List<FishSlot>();
    private readonly Dictionary<int, Sprite> _fishIcons = new Dictionary<int, Sprite>();
    private readonly Dictionary<int, int> _fishCounts = new Dictionary<int, int>();
    private readonly List<int> _fishOrder = new List<int>();
    private Rect _lastSafeArea;
    private Vector2Int _lastScreen;
    private float _previousHp;
    private Coroutine _flash;

    private void OnEnable()
    {
        _previousHp = _stats.CurrentHp;
        _stats.OnHpChanged += HandleHpChanged;
        _damageFlash.alpha = 0f;
        _damageFlash.gameObject.SetActive(true);

        if (_inventory != null)
        {
            _inventory.OnWeightChanged += UpdateFishRows;
            UpdateFishRows(_inventory.CurrentWeight, _inventory.MaxWeight);
        }
    }

    private void OnDisable()
    {
        _stats.OnHpChanged -= HandleHpChanged;
        if (_inventory != null)
            _inventory.OnWeightChanged -= UpdateFishRows;

        if (_flash != null)
            StopCoroutine(_flash);

        _flash = null;
        _damageFlash.alpha = 0f;
    }

    private void LateUpdate()
    {
        UpdateSafeArea();

        UpdateOxygen();

        float hp = _stats.CurrentHp;
        float maxHp = _stats.MaxHp;
        _healthText.SetText("{0:0} / {1:0}", Mathf.CeilToInt(hp), maxHp);

        if (_vitalsHealthRing != null)
        {
            float healthRatio = maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
            _vitalsHealthRing.fillAmount = healthRatio;
        }

        _depthText.SetText("{0:0} m", Mathf.FloorToInt(_depth.CurrentDepth));
        _catchText.SetText("{0:0.0} / {1:0.0} kg", _inventory.CurrentWeight, _inventory.MaxWeight);
    }

    private void UpdateFishRows( float currentWeight, float maxWeight )
    {
        _fishCounts.Clear();
        _fishOrder.Clear();

        foreach( int fishId in _inventory.FishList )
            CountFish( fishId );

        for( int i = 0; i < _fishOrder.Count; i++ )
        {
            if( i == _fishSlots.Count )
                _fishSlots.Add( CreateFishSlot( i ) );

            int fishId = _fishOrder[ i ];
            var slot = _fishSlots[ i ];
            if( !_fishIcons.TryGetValue( fishId, out Sprite icon ) )
            {
                icon = Resources.Load<Sprite>( $"Art/Fish/FS{fishId}" );
                _fishIcons.Add( fishId, icon );
            }

            slot.Icon.sprite = icon;
            slot.Icon.enabled = icon != null;
            if( icon != null )
                slot.Count.SetText( "\u00d7 {0:0}", _fishCounts[ fishId ] );
            else
                slot.Count.text = $"{fishId} \u00d7 {_fishCounts[ fishId ]}";

            slot.Rect.gameObject.SetActive( true );
        }

        for( int i = _fishOrder.Count; i < _fishSlots.Count; i++ )
            _fishSlots[ i ].Rect.gameObject.SetActive( false );
    }

    private FishSlot CreateFishSlot( int index )
    {
        var rect = new GameObject( "Fish Slot", typeof( RectTransform ) ).GetComponent<RectTransform>();
        rect.SetParent( _catchText.rectTransform.parent, false );
        rect.anchorMin = rect.anchorMax = new Vector2( 1f, 0.5f );
        rect.pivot = new Vector2( 1f, 0.5f );
        rect.sizeDelta = new Vector2( 140f, 55f );
        rect.anchoredPosition = new Vector2( -28f - 144f * (1 - index % 2), -53f - 58f * (index / 2) );

        var icon = new GameObject( "Icon", typeof( RectTransform ), typeof( Image ) ).GetComponent<Image>();
        icon.rectTransform.SetParent( rect, false );
        icon.rectTransform.anchorMin = Vector2.zero;
        icon.rectTransform.anchorMax = Vector2.one;
        icon.rectTransform.offsetMin = Vector2.zero;
        icon.rectTransform.offsetMax = new Vector2( -64f, 0f );
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        var count = new GameObject( "Count", typeof( RectTransform ), typeof( TextMeshProUGUI ) ).GetComponent<TMP_Text>();
        count.rectTransform.SetParent( rect, false );
        count.rectTransform.anchorMin = Vector2.zero;
        count.rectTransform.anchorMax = Vector2.one;
        count.rectTransform.offsetMin = Vector2.zero;
        count.rectTransform.offsetMax = Vector2.zero;
        count.font = _catchText.font;
        count.fontSharedMaterial = _catchText.fontSharedMaterial;
        count.fontSize = 22f;
        count.color = _catchText.color;
        count.alignment = TextAlignmentOptions.MidlineRight;
        count.raycastTarget = false;

        return new FishSlot { Rect = rect, Icon = icon, Count = count };
    }


    private void CountFish( int fishId )
    {
        if( !_fishCounts.TryGetValue( fishId, out int count ) )
            _fishOrder.Add( fishId );

        _fishCounts[ fishId ] = count + 1;
    }

    private void UpdateOxygen()
    {
        if (_oxygen == null) return;

        float oxygen = _oxygen.CurrentOxygen;
        float maxOxygen = _oxygen.MaxOxygen;
        float ratio = maxOxygen > 0f ? Mathf.Clamp01(oxygen / maxOxygen) : 0f;

        if (_oxygenText != null)
        {
            _oxygenText.SetText("{0:0}/{1:0}", Mathf.CeilToInt(oxygen), maxOxygen);
            _oxygenText.color = ratio <= 0.2f
                ? new Color32(255, 140, 125, 255)
                : new Color32(255, 239, 203, 255);
        }

        if (_oxygenFill != null)
            _oxygenFill.anchorMax = new Vector2(ratio, 1f);

        if (_vitalsOxygenWater != null && _vitalsOxygenWater.parent is RectTransform tank)
        {
            float halfTankHeight = tank.rect.height * 0.5f;
            float waveTopMargin = _vitalsOxygenWater.rect.height * 0.06f;
            Vector2 waterPosition = _vitalsOxygenWater.anchoredPosition;
            waterPosition.y = Mathf.Lerp(-halfTankHeight, halfTankHeight + waveTopMargin, ratio);
            _vitalsOxygenWater.anchoredPosition = waterPosition;
        }

        if (_vitalsOxygenText != null)
            _vitalsOxygenText.SetText("{0:0}/{1:0}", Mathf.CeilToInt(oxygen), maxOxygen);
    }

    private void UpdateSafeArea()
    {
        Rect safe = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (screen.x <= 0 || screen.y <= 0 || (safe == _lastSafeArea && screen == _lastScreen))
            return;

        _lastSafeArea = safe;
        _lastScreen = screen;
        _safeArea.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
        _safeArea.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
        _safeArea.offsetMin = _safeArea.offsetMax = Vector2.zero;
    }

    private void HandleHpChanged(float current, float max)
    {
        if (current < _previousHp)
        {
            if (_flash != null)
                StopCoroutine(_flash);

            _flash = StartCoroutine(FlashDamage());
        }

        _previousHp = current;
    }

    private IEnumerator FlashDamage()
    {
        _damageFlash.alpha = 1f;
        yield return new WaitForSecondsRealtime(0.12f);

        const float fadeDuration = 0.20f;
        for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            _damageFlash.alpha = 1f - elapsed / fadeDuration;
            yield return null;
        }

        _damageFlash.alpha = 0f;
        _flash = null;
    }
}
