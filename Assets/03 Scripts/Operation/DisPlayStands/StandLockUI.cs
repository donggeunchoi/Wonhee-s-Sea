using System;
using System.Collections.Generic;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

public sealed class StandLockUI : MonoBehaviour
{
    private const float HeightAboveStand = 1.6f;
    private const float CanvasScale = 0.012f;
    private RectTransform panel;
    private Button button;
    private UserManager user;
    private Camera sceneCamera;
    private StandData stand;
    private List<StandRecipeInputData> inputs;
    private bool useSecondInput;
    private Action onUnlocked;

    internal void Initialize(UserManager user, StandData stand, List<StandRecipeInputData> inputs,
        bool useSecondInput, Action onUnlocked)
    {
        this.user = user;
        this.stand = stand;
        this.inputs = inputs;
        this.useSecondInput = useSecondInput;
        this.onUnlocked = onUnlocked;

        var lockObject = new GameObject("Lock", typeof(RectTransform), typeof(Canvas), typeof(WorldSpaceUIRaycaster));
        panel = (RectTransform)lockObject.transform;
        panel.SetParent(transform, false);
        panel.localPosition = Vector3.up * HeightAboveStand;
        panel.localScale = Vector3.one * CanvasScale;
        panel.sizeDelta = new Vector2(116f, 38f);
        var canvas = lockObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        sceneCamera = Camera.main;
        canvas.worldCamera = sceneCamera;

        var background = lockObject.AddComponent<Image>();
        background.color = new Color(0.17f, 0.23f, 0.28f, 0.96f);
        button = lockObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(Purchase);

        Color gold = new Color(1f, 0.80f, 0.37f);
        AddIconPart("Shackle top", new Vector2(-36f, 10f), new Vector2(10f, 3f), gold);
        AddIconPart("Shackle left", new Vector2(-41f, 6f), new Vector2(3f, 9f), gold);
        AddIconPart("Shackle right", new Vector2(-31f, 6f), new Vector2(3f, 9f), gold);
        AddIconPart("Lock body", new Vector2(-36f, -4f), new Vector2(19f, 13f), gold);
        AddIconPart("Keyhole", new Vector2(-36f, -4f), new Vector2(3f, 5f), background.color);

        var price = new GameObject("Price", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        price.rectTransform.SetParent(panel, false);
        price.rectTransform.anchoredPosition = new Vector2(13f, 0f);
        price.rectTransform.sizeDelta = new Vector2(82f, 38f);
        price.alignment = TextAlignmentOptions.Center;
        price.enableAutoSizing = true;
        price.fontSizeMin = 11f;
        price.fontSizeMax = 23f;
        price.raycastTarget = false;
        price.text = stand != null && stand.cost >= 0 ? stand.cost.ToString("N0") : string.Empty;

        user.OnCollectionChanged.Subscribe(_ => Refresh()).AddTo(this);
        user.OnResources.Subscribe(_ => Refresh()).AddTo(this);
        Refresh();
    }

    private void AddIconPart(string name, Vector2 position, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.rectTransform.SetParent(panel, false);
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.color = color;
        image.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (panel != null && sceneCamera != null)
            panel.rotation = sceneCamera.transform.rotation;
    }

    private void Refresh()
    {
        if (user.IsStandUnlocked(stand?.standId ?? 0))
        {
            panel.gameObject.SetActive(false);
            onUnlocked?.Invoke();
            onUnlocked = null;
            Destroy(this);
            return;
        }

        button.interactable = stand != null && stand.cost >= 0 &&
            user.MeetsStandRequirements(inputs, useSecondInput);
    }

    private void Purchase()
    {
        user.TryUnlockStand(stand, inputs, useSecondInput);
    }

    private void OnDestroy()
    {
        if (panel != null)
            Destroy(panel.gameObject);
    }
}
