using System.Collections;
using System.Collections.Generic;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : Singleton<UIManager>
{
    [Header("골드")]
    [SerializeField]
    TextMeshProUGUI txGold;
    [SerializeField]
    Image imgGold;

    [Header("다이아")]
    [SerializeField]
    TextMeshProUGUI txDia;
    [SerializeField]
    Image imgDia;

    [Header("강화석")]
    [SerializeField]
    TextMeshProUGUI txEnchant;
    [SerializeField]
    Image imgEnchant;

    [Header("레벨")]
    [SerializeField]
    TextMeshProUGUI txLevel;
    [Header("평판")]
    [SerializeField]
    TextMeshProUGUI txRating;

    [Header("상점 팝업")]
    [SerializeField]
    GameObject storePopup;

    [Header( "설정 팝업" )]
    [SerializeField]
    GameObject popupBoxSetting;

    [SerializeField] private TMP_FontAsset mainQuestFont;
    private TextMeshProUGUI mainQuestText;

    private void Awake()
    {
        UserManager.Ins.OnResources.AsObservable().Subscribe(_ =>
        {
            InitData();
        }).AddTo(this);

        InitData();
    }

    private void Start()
    {
        if (gameObject.scene.name != "TownScene_Stage1")
            return;

        var user = UserManager.Ins;
        user.InitializeTownCollections();

        var canvas = txGold.canvas.rootCanvas;
        var panel = new GameObject("MainQuestHUD", typeof(RectTransform), typeof(Image));
        panel.layer = canvas.gameObject.layer;
        var panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(canvas.transform, false);
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(16f, -212f);
        panelRect.sizeDelta = new Vector2(265f, 68f);
        var background = panel.GetComponent<Image>();
        background.color = new Color(0.09f, 0.15f, 0.19f, 0.92f);
        background.raycastTarget = false;

        var label = new GameObject("Progress", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.layer = panel.layer;
        mainQuestText = label.GetComponent<TextMeshProUGUI>();
        var textRect = mainQuestText.rectTransform;
        textRect.SetParent(panelRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 4f);
        textRect.offsetMax = new Vector2(-12f, -4f);
        mainQuestText.font = mainQuestFont;
        mainQuestText.color = Color.white;
        mainQuestText.fontSize = 20f;
        mainQuestText.alignment = TextAlignmentOptions.MidlineLeft;
        mainQuestText.raycastTarget = false;

        user.OnMainQuestChanged.Subscribe(_ => RefreshMainQuest(user)).AddTo(this);
        RefreshMainQuest(user);
    }

    private void RefreshMainQuest(UserManager user)
    {
        var quest = user.ActiveMainQuest;
        if (quest == null)
        {
            mainQuestText.text = "메인 퀘스트 완료";
            return;
        }

        double progress = System.Math.Min(quest.Target, user.GetMainQuestProgress(quest));
        mainQuestText.text = $"{quest.Label}\n{progress:0} / {quest.Target}";
    }

    void InitData()
    {
        txLevel.text = string.Format("Lv.{0}", UserManager.Ins.userInfo.level);
        txGold.text = string.Format("{0}", UserManager.Ins.userInfo.gold);
        txRating.text = string.Format("{0}", UserManager.Ins.userInfo.exp);

        //UserInfo 다이아,강화석 추가 필요
        txDia.text = string.Format("{0}", UserManager.Ins.userInfo.dia);
        txEnchant.text = string.Format("{0}", UserManager.Ins.userInfo.enchant);

        imgGold.sprite = SpriteManager.Ins.OnGetSprite(EItemType.Gold);
        imgDia.sprite = SpriteManager.Ins.OnGetSprite(EItemType.Dia);
        imgEnchant.sprite = SpriteManager.Ins.OnGetSprite(EItemType.Enchant);
    }

    public void OnClickStore()
    {
        Debug.LogWarning("상점 버튼 눌림");
        storePopup.SetActive(true);
    }

    public void OnClickTown()
    {
        Debug.LogWarning("타운 버튼 눌림");
        storePopup.SetActive(false);
    }

    public void OnClickDungeonScene()
    {
        UserManager.Ins.SetDungeonSpawnFishIdsFromPlacedStands();
        SceneManager.LoadScene("Gwang_DungeonScene");
    }

    public void OnClickSetting()
    {
        if( popupBoxSetting != null )
            popupBoxSetting.SetActive( true );
    }

    public void OnClickCloseSetting()
    {
        if( popupBoxSetting != null )
            popupBoxSetting.SetActive( false );
    }
}
