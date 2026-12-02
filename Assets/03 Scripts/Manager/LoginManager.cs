using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoginManager : MonoBehaviour
{
    [Header("로그인 버튼들")]
    [SerializeField] private GameObject objAuthGroup;
    [SerializeField] private Button btAuthGoogle;
    [SerializeField] private Button btAuthGuest;

    [Header("로그인 진행 상황")]
    [SerializeField] private Text txLoading;
    [SerializeField] private TextMeshProUGUI txLoad;

    [Header("로그인 후 이동할 씬 이름")]
    [SerializeField] private string nextSceneName;

    private bool isInitDone = false;
    private bool isLoginDone = false;
    private bool isChartDataLoaded = false;
    private bool isGameDataLoaded = false;

    private bool isLoginInProgress = false;
    private bool isSceneLoading = false;
    private bool isDataLoadFailed = false;
    private bool isButtonBound = false;

    private int totalCount = 0;
    const float DATA_LOAD_TIMEOUT = 45f;
    float dataLoadStartedAt;
    bool isRetryInitialization;
    bool wasGoogleButtonActive;
    string guestButtonLabel;

    private readonly HashSet<EGameData> loadedGameData = new HashSet<EGameData>();

    private void Start()
    {
        totalCount = BackendManager.RequiredGameData.Count;
        loadedGameData.Clear();
        wasGoogleButtonActive = btAuthGoogle != null && btAuthGoogle.gameObject.activeSelf;
        if( btAuthGuest != null )
        {
            var txTMP = btAuthGuest.GetComponentInChildren<TMP_Text>( true );
            var txLegacy = btAuthGuest.GetComponentInChildren<Text>( true );
            guestButtonLabel = txTMP != null ? txTMP.text : txLegacy != null ? txLegacy.text : string.Empty;
        }

        SetLoadingMessage( UserManager.Ins.GetString( StringID.BOOT_INIT ) );
        SetAuthGroupActive(false);

        SetLoginButtons();
        SubscribeBackendEvents();

        BackendManager.Ins.InitBackEnd();
    }

    // 백엔드 이벤트 구독
    private void SubscribeBackendEvents()
    {
        BackendManager.Ins.OnInitBackEnd
            .Subscribe(OnBackendInitialized)
            .AddTo(this);

        BackendManager.Ins.OnBackEndLogin
            .Subscribe(OnBackendLoginResult)
            .AddTo(this);

        BackendManager.Ins.OnGetLoadData
            .Subscribe(OnGameDataLoaded)
            .AddTo(this);

        BackendManager.Ins.OnLoadGameDataFailed.Subscribe( OnGameDataLoadFailed ).AddTo( this );

        BackendManager.Ins.OnLoadAllChartData
            .Subscribe(OnChartLoadResult)
            .AddTo(this);
    }

    // 백엔드 초기화 결과
    private void OnBackendInitialized(bool success)
    {
        if (!success)
        {
            isInitDone = false;

            Debug.LogError("[Login] Backend initialization failed.");
            ShowRetry( StringID.BOOT_FAIL, true );

            return;
        }

        isInitDone = true;
        isRetryInitialization = false;
        ReflashRetryButton( false );

        Debug.Log("[Login] Backend initialization success.");

        SetLoadingMessage( string.Empty );
        SetAuthGroupActive(true);
    }

    // 로그인 버튼 이벤트 등록
    public void SetLoginButtons()
    {
        if (isButtonBound)
            return;

        isButtonBound = true;

        if (btAuthGuest != null)
        {
            btAuthGuest.OnClickAsObservable()
                .ThrottleFirst(TimeSpan.FromSeconds(1))
                .Subscribe(_ => TryLogin(false))
                .AddTo(this);
        }

        if (btAuthGoogle != null)
        {
            btAuthGoogle.OnClickAsObservable()
                .ThrottleFirst(TimeSpan.FromSeconds(1))
                .Subscribe(_ => OnClickGoogleLogin())
                .AddTo(this);
        }
    }

    // 구글 로그인 버튼
    public void OnClickGoogleLogin()
    {
        TryLogin(true);
    }

    // 공통 로그인 요청
    private void TryLogin(bool isGoogle)
    {
        if( isRetryInitialization )
        {
            isRetryInitialization = false;
            SetAuthGroupActive( false );
            SetLoadingMessage( UserManager.Ins.GetString( StringID.BOOT_INIT ) );
            try
            {
                BackendManager.Ins.InitBackEnd();
            }
            catch( Exception exception )
            {
                Debug.LogError( "[Login] Initialization retry exception: " + exception );
                ShowRetry( StringID.BOOT_FAIL, true );
            }
            return;
        }

        if( isDataLoadFailed && isLoginDone )
        {
            LoadGameData();
            return;
        }

        if (!isInitDone)
        {
            SetLoadingMessage( UserManager.Ins.GetString( StringID.STILL_INIT ) );
            return;
        }

        if (isLoginDone || isLoginInProgress || isSceneLoading)
            return;

        if (isGoogle && Application.isEditor)
        {
            SetLoadingMessage( UserManager.Ins.GetString( StringID.GOOGLE_DEVICE ) );
            return;
        }

        isLoginInProgress = true;

        SetAuthGroupActive(false);

        SetLoadingProgress( UserManager.Ins.GetString( isGoogle ? StringID.GOOGLE_LOGIN : StringID.GUEST_PROGRESS ) );

        try
        {
            if (isGoogle)
                BackendManager.Ins.LoginGoogle();
            else
                BackendManager.Ins.LoginGuest();
        }
        catch (Exception exception)
        {
            isLoginInProgress = false;

            Debug.LogError("[Login] Login exception: " + exception);
            SetLoadingMessage( UserManager.Ins.GetString( StringID.LOGIN_ERROR ) );
            SetAuthGroupActive(true);
        }
    }

    // 공통 로그인 결과
    private void OnBackendLoginResult(bool success)
    {
        if (isLoginDone || isSceneLoading)
            return;

        isLoginInProgress = false;

        if (!success)
        {
            string errorMessage = BackendManager.Ins.LastLoginError;

            Debug.LogError("[Login] Login failed: " + errorMessage);

            SetLoadingMessage( UserManager.Ins.GetString( StringID.LOGIN_FAILED ) );
            SetAuthGroupActive(true);

            return;
        }

        isLoginDone = true;
        LoadGameData();
    }

    void LoadGameData()
    {
        isGameDataLoaded = false;
        isChartDataLoaded = false;
        isDataLoadFailed = false;

        loadedGameData.Clear();
        dataLoadStartedAt = Time.realtimeSinceStartup;
        ReflashRetryButton( false );

        SetAuthGroupActive(false);
        ReflashDataLoadingProgress();

        Debug.Log("[Login] Authentication success. Starting data loading.");

        try
        {
            BackendManager.Ins.LoadAll();
            BackendManager.Ins.LoadAllChartData();
        }
        catch (Exception exception)
        {
            Debug.LogError("[Login] Data loading exception: " + exception);
            ShowRetry( StringID.DATA_LOAD_ERROR );
        }
    }

    // 게임 데이터 로드 결과
    private void OnGameDataLoaded(EGameData gameData)
    {
        if( !isLoginDone || isSceneLoading || isDataLoadFailed )
            return;

        if (!loadedGameData.Add(gameData))
        {
            Debug.LogWarning("[Login] Duplicate game data response: " + gameData);
            return;
        }

        int loadedCount = loadedGameData.Count;

        Debug.Log($"[Login] Game data loaded: {gameData} ({loadedCount}/{totalCount})");

        isGameDataLoaded = loadedCount == totalCount;
        ReflashDataLoadingProgress();

        if( !isGameDataLoaded )
            return;

        Debug.Log("[Login] All game data loaded.");

        TryMoveScene();
    }

    private void OnGameDataLoadFailed( EGameData gameData )
    {
        if( !isLoginDone || isSceneLoading || isDataLoadFailed )
            return;

        ShowRetry( StringID.USERDATA_FAILED );
    }

    // 전체 차트 로드 결과
    private void OnChartLoadResult(bool success)
    {
        if( !isLoginDone || isSceneLoading || isDataLoadFailed )
            return;

        isChartDataLoaded = success;
        if (!success)
        {
            Debug.LogError("[Login] Chart loading failed.");
            ShowRetry( StringID.CHART_FAILED );
            return;
        }

        Debug.Log("[Login] All chart data loaded.");

        ReflashDataLoadingProgress();
        TryMoveScene();
    }

    private void ReflashDataLoadingProgress()
    {
        if( isGameDataLoaded && isChartDataLoaded )
            return;

        if( !isGameDataLoaded )
        {
            SetLoadingProgress( string.Format( UserManager.Ins.GetString( StringID.USERDATA_PROGRESS ), loadedGameData.Count, totalCount ) );
            return;
        }

        SetLoadingProgress( UserManager.Ins.GetString( StringID.CHART_LOADING ) );
    }

    private void SetLoadingProgress( string message )
    {
        const int AUTH_AND_CHART_STEP_COUNT = 2;
        int completedSteps = loadedGameData.Count + ( isLoginDone ? 1 : 0 ) + ( isChartDataLoaded ? 1 : 0 );
        int progress = completedSteps * 100 / ( totalCount + AUTH_AND_CHART_STEP_COUNT );
        SetLoadingMessage( string.Format( UserManager.Ins.GetString( StringID.LOADING_PROGRESS ), progress, message ) );
    }

    // 게임 씬 이동 조건 검사
    private void TryMoveScene()
    {
        if (!isLoginDone)
            return;

        if (!isGameDataLoaded)
            return;

        if (!isChartDataLoaded)
            return;

        if (isSceneLoading)
            return;

        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogError("[Login] Next scene name is empty.");
            SetLoadingMessage( UserManager.Ins.GetString( StringID.NO_SCENE ) );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError("[Login] Scene not found in build: " + nextSceneName);
            SetLoadingMessage( UserManager.Ins.GetString( StringID.MISSING_SCENE ) );
            return;
        }

        isSceneLoading = true;

        SetLoadingProgress( UserManager.Ins.GetString( StringID.LOAD_DONE ) );
        Observable.NextFrame().Subscribe( _ => LoadGameScene() ).AddTo( this );
    }

    private void LoadGameScene()
    {
        Debug.Log("[Login] Loading game scene: " + nextSceneName);

        try
        {
            SceneManager.LoadScene(nextSceneName);
        }
        catch (Exception exception)
        {
            isSceneLoading = false;

            Debug.LogError("[Login] Scene loading failed: " + exception);
            ShowRetry( StringID.SCENE_FAILED );
        }
    }

    private void Update()
    {
        if( isLoginDone && isSceneLoading == false && isDataLoadFailed == false && ( isGameDataLoaded == false || isChartDataLoaded == false ) && Time.realtimeSinceStartup - dataLoadStartedAt >= DATA_LOAD_TIMEOUT )
            ShowRetry( StringID.DATA_LOAD_ERROR );
    }

    void ShowRetry( int stringID, bool retryInitialization = false )
    {
        isRetryInitialization = retryInitialization;
        isDataLoadFailed = retryInitialization == false;
        SetLoadingMessage( UserManager.Ins.GetString( stringID ) );
        ReflashRetryButton( true );
        SetAuthGroupActive( true );
    }

    void ReflashRetryButton( bool isRetry )
    {
        if( btAuthGoogle != null )
            btAuthGoogle.gameObject.SetActive( isRetry == false && wasGoogleButtonActive );

        if( btAuthGuest == null )
            return;

        string label = UserManager.Ins != null ? UserManager.Ins.GetString( isRetry ? StringID.RETRY : StringID.GUEST_LOGIN ) : guestButtonLabel;
        var txTMP = btAuthGuest.GetComponentInChildren<TMP_Text>( true );
        var txLegacy = btAuthGuest.GetComponentInChildren<Text>( true );
        if( txTMP != null )
            txTMP.text = label;
        if( txLegacy != null )
            txLegacy.text = label;
    }

    // 공통 로딩 메시지 출력
    private void SetLoadingMessage(string message)
    {
        if (txLoading != null)
            txLoading.text = message;

        if (txLoad != null)
            txLoad.text = message;
    }

    // 로그인 버튼 그룹 활성화
    private void SetAuthGroupActive(bool active)
    {
        if (objAuthGroup != null)
            objAuthGroup.SetActive(active);
    }
}
