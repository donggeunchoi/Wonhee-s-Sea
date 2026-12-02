using BackEnd;
using BackEnd.BackndNewtonsoft.Json;
using LitJson;
using System;
using System.Collections;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

public partial class BackendManager : Singleton<BackendManager>
{
    public static IReadOnlyList<EGameData> RequiredGameData { get; } = Array.AsReadOnly( new[] { EGameData.UserInfo, EGameData.DungeonInfo, EGameData.BuildingInfo, EGameData.EquipInfo } );
    PuserInfo userInfo = new PuserInfo();
    PDungeonInfo dungeonInfo = new PDungeonInfo();
    PEquipInfo equipInfo = new PEquipInfo();
    string savedBuildingInfo;
    bool buildingSaveRequiresMigration;
    bool saveInProgress;
    bool saveRequested;
    float retrySaveAt;
    const float SAVE_RESPONSE_TIMEOUT = 45f;
    float saveStartedAt;
    int saveRequestVersion;
    int gameDataLoadVersion;
    readonly HashSet<EGameData> loadedGameData = new HashSet<EGameData>();
    public bool IsGameDataReady => loadedGameData.Count == RequiredGameData.Count;
    public bool IsSaving => saveInProgress || saveRequested;
    public string LastSaveError { get; private set; } = "";
   
    [Header("뒤끝 차트 고정 데이터")]
    public List<FishData> fishDatas = new List<FishData>();
    public List<ItemDataTable> itemDataTables = new List<ItemDataTable>();
    public List<StandData> standDatas = new List<StandData>();
    public List<EquipmentData> equipmentDatas = new List<EquipmentData>();
    public List<IngredientData> ingredientDatas = new List<IngredientData>();
    public List<StandRecipeData> standRecipeDatas = new List<StandRecipeData>();
    public List<StandRecipeInputData> standRecipeInputDatas = new List<StandRecipeInputData>();
    public List<DisplayStandData> displayStandDatas = new List<DisplayStandData>();
    public List<StoreData> storeDatas = new List<StoreData>();
    public List<EmployeeRouteData> employeeRouteDatas = new List<EmployeeRouteData>();
    public List<QuestData> questDatas = new List<QuestData>();

    public Subject<bool> OnInitBackEnd = new Subject<bool>();
    public Subject<bool> OnBackEndLogin = new Subject<bool>();
    public Subject<EGameData> OnGetLoadData = new Subject<EGameData>();
    public Subject<EGameData> OnLoadGameDataFailed = new Subject<EGameData>();
    public Subject<bool> OnLoadAllChartData = new Subject<bool>();
    public Subject<bool> OnLoadChartItem = new Subject<bool>();
    public Subject<bool> test = new Subject<bool>();

    //던전에서 경영 넘어올때 던져주는 데이터
    public Subject<string> OnTossFish = new Subject<string>();

    private BackendReturnObject backendInit = null;

    [Header("Chart File Id")]
    [SerializeField] private string fishChartFileId = "";
    [SerializeField] private string itemDataTableChartFileId = "";
    [SerializeField] private string standChartFileId = "";
    [SerializeField] private string equipmentChartFileId = "";
    [SerializeField] private string ingredientChartFileId = "";
    [SerializeField] private string standRecipeChartFileId = "";
    [SerializeField] private string standRecipeInputChartFileId = "";
    [SerializeField] private string displayStandChartFileId = "";
    [SerializeField] private string storeDataId = "";
    [SerializeField] string employeeRouteDataID = "";
    [SerializeField] string questDataId = "";
    [SerializeField] string stringChartFileId = "";

    public Subject<bool> OnChangedLoginGoogle = new Subject<bool>();

    public bool IsBackendLoggedIn { get; private set; }
    public bool IsGuestAccount { get; private set; }

    public string LastLoginError { get; private set; } = "";
    public string LastGoogleLinkError { get; private set; } = "";

    private bool isAuthRequestInProgress;
    private bool isGoogleLinkInProgress;

    public void InitBackEnd()
    {
        if (backendInit != null)
            return;

        backendInit = Backend.Initialize();

        if (backendInit.IsSuccess())
        {
            if (GetComponent<SendQueueMgr>() == null)
                gameObject.AddComponent<SendQueueMgr>();

            Debug.Log("[Backend] Initialize success");
            OnInitBackEnd.OnNext(true);
        }
        else
        {
            Debug.LogError("[Backend] Initialize failed: " + backendInit);
            OnInitBackEnd.OnNext(false);
        }
    }


    // 구글 로그인
    public void LoginGoogle()
    {
        if (!BeginAuthentication()) return;

        RequestGoogleToken(false, (bool isSuccess, string errorMessage, string token) =>
        {
            if (!isSuccess || string.IsNullOrEmpty(token))
            {
                FailAuthentication("Google authentication failed: " + errorMessage);
                return;
            }

            AuthorizeGoogleToken(token);
        });
    }

    // 외부에서 구글 토큰을 전달받는 방식
    public void LoginGoogle(string token)
    {
        if (!BeginAuthentication()) return;

        AuthorizeGoogleToken(token);
    }

    // 로그인 중복 요청 방지
    private bool BeginAuthentication()
    {
        if (isAuthRequestInProgress || isGoogleLinkInProgress)
        {
            Debug.LogWarning("[Backend] Authentication is already in progress.");
            return false;
        }

        if (IsBackendLoggedIn)
        {
            Debug.LogWarning("[Backend] Already logged in.");
            return false;
        }

        LastLoginError = "";
        isAuthRequestInProgress = true;
        return true;
    }

    // 구글 토큰을 이용한 뒤끝 로그인
    private void AuthorizeGoogleToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            FailAuthentication("Google token is empty.");
            return;
        }

        SendQueue.Enqueue(Backend.BMember.AuthorizeFederation, token, FederationType.Google, callback =>
        {
            if (callback == null || !callback.IsSuccess())
            {
                FailAuthentication("Google federation failed: " + callback);
                return;
            }

            IsGuestAccount = false;

            Debug.Log("[Backend] Google federation success.");

            LoginGetUserInfo();
        });
    }

    // 게스트 로그인
    public void LoginGuest()
    {
        if (!BeginAuthentication()) return;

        SendQueue.Enqueue(Backend.BMember.GuestLogin, callback =>
        {
            if (callback == null || !callback.IsSuccess())
            {
                FailAuthentication("GuestLogin failed: " + callback);
                return;
            }

            IsGuestAccount = true;

            Debug.Log("[Backend] Guest login success.");

            LoginGetUserInfo();
        });
    }

    // 게스트 계정을 구글 계정으로 연동
    public void LinkGuestToGoogle()
    {
        if (!BeginGoogleLink()) return;

        RequestGoogleToken(true, (bool isSuccess, string errorMessage, string token) =>
        {
            if (!isSuccess || string.IsNullOrEmpty(token))
            {
                FinishGoogleLink(false, "Google authentication for linking failed: " + errorMessage);
                return;
            }

            ChangeGuestToGoogle(token);
        });
    }

    // 이미 구글 토큰을 가지고 있는 경우 연동
    public void LinkGuestToGoogle(string token)
    {
        if (!BeginGoogleLink()) return;

        ChangeGuestToGoogle(token);
    }

    // 계정 연동 시작 조건 확인
    private bool BeginGoogleLink()
    {
        if (isAuthRequestInProgress || isGoogleLinkInProgress)
        {
            Debug.LogWarning("[Backend] Another authentication operation is in progress.");
            return false;
        }

        if (!IsBackendLoggedIn || !IsGuestAccount)
        {
            FinishGoogleLink(false, "A guest account must be logged in before linking.");
            return false;
        }

        LastGoogleLinkError = "";
        isGoogleLinkInProgress = true;

        return true;
    }

    // 게스트에서 구글 계정으로 변경
    private void ChangeGuestToGoogle(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            FinishGoogleLink(false, "Google token for linking is empty.");
            return;
        }

        SendQueue.Enqueue(Backend.BMember.ChangeCustomToFederation, token, FederationType.Google, callback =>
        {
            if (callback == null || !callback.IsSuccess())
            {
                string errorMessage = callback == null ? "Empty BACKND response." : callback.ToString();

                if (callback != null && callback.GetStatusCode() == "409")
                    errorMessage = "This Google account is already connected to another account. " + errorMessage;

                FinishGoogleLink(false, errorMessage);
                return;
            }

            IsGuestAccount = false;

            // 연동 성공 후 기존 로컬 게스트 인증 정보 삭제
            Backend.BMember.DeleteGuestInfo();

            Debug.Log("[Backend] Guest account linked to Google successfully.");

            FinishGoogleLink(true, "");
        });
    }

    // 구글 계정 연동 결과 전달
    private void FinishGoogleLink(bool success, string errorMessage)
    {
        isGoogleLinkInProgress = false;

        LastGoogleLinkError = success ? "" : errorMessage;

        if (!success)
            Debug.LogError("[Backend] Google account linking failed: " + errorMessage);

        OnChangedLoginGoogle.OnNext(success);
    }

    // Android / iOS 구글 토큰 요청
    private void RequestGoogleToken(bool forceAccountSelection, Action<bool, string, string> callback)
    {
#if UNITY_ANDROID && !UNITY_EDITOR

       if (forceAccountSelection)
{
    TheBackend.ToolKit.GoogleLogin.Android.GoogleSignOut(true, (bool isSuccess, string errorMessage) =>
    {
        if (!isSuccess)
        {
            callback(false, "GoogleSignOut failed: " + errorMessage, "");
            return;
        }

        TheBackend.ToolKit.GoogleLogin.Android.GoogleLogin(true, (bool success, string error, string token) =>
        {
            callback(success, error, token);
        });
    }); 

    return;
}

TheBackend.ToolKit.GoogleLogin.Android.GoogleLogin(true, (bool success, string error, string token) =>
{
    callback(success, error, token);
});

#elif UNITY_IOS && !UNITY_EDITOR

        if (forceAccountSelection)
        {
            TheBackend.ToolKit.GoogleLogin.iOS.GoogleSignOut((bool isSuccess, string errorMessage) =>
            {
                if (!isSuccess)
                {
                    callback(false, "GoogleSignOut failed: " + errorMessage, "");
                    return;
                }

                TheBackend.ToolKit.GoogleLogin.iOS.GoogleLogin((bool success, string error, string token) =>
                {
                    callback(success, error, token);
                });
            });

            return;
        }

        TheBackend.ToolKit.GoogleLogin.iOS.GoogleLogin((bool success, string error, string token) =>
        {
            callback(success, error, token);
        });

#else

        callback(false, "Google login requires Android or iOS device.", "");

#endif
    }

    // 로그인 실패 처리
    private void FailAuthentication(string errorMessage)
    {
        isAuthRequestInProgress = false;

        IsBackendLoggedIn = false;
        IsGuestAccount = false;

        LastLoginError = errorMessage;

        Debug.LogError("[Backend] " + errorMessage);

        OnBackEndLogin.OnNext(false);
    }

    // 테스트용 게스트 계정 초기화
    [ContextMenu("테스트용 게스트 정보 초기화")]
    public void ResetGuestForTest()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD

        if (IsBackendLoggedIn || isAuthRequestInProgress)
        {
            Debug.LogWarning("[Backend] Reset guest info only while logged out.");
            return;
        }

        Backend.BMember.DeleteGuestInfo();

        LoginGuest();

#else

        Debug.LogWarning("[Backend] ResetGuestForTest is disabled in release builds.");

#endif
    }

    // 로그인 성공 후 유저 정보 로드
    private void LoginGetUserInfo()
    {
        SendQueue.Enqueue(Backend.BMember.GetUserInfo, bro =>
        {
            if (bro == null || !bro.IsSuccess())
            {
                FailAuthentication("GetUserInfo failed: " + bro);
                return;
            }

            var json = bro.GetReturnValuetoJSON();

            if (json == null || !json.ContainsKey("row") || json["row"] == null)
            {
                FailAuthentication("GetUserInfo response has no row.");
                return;
            }

            JsonData row = json["row"];

            if (row.ContainsKey("nickname") && row["nickname"] != null)
                UserManager.Ins.userNickName = row["nickname"].ToString();

            if (row.ContainsKey("inDate") && row["inDate"] != null)
                UserManager.Ins.userIndate = row["inDate"].ToString();

            if (row.ContainsKey("gamerId") && row["gamerId"] != null)
                UserManager.Ins.userGamerID = row["gamerId"].ToString();

            if (row.ContainsKey("subscriptionType") && row["subscriptionType"] != null)
                IsGuestAccount = row["subscriptionType"].ToString() == "customSignUp";

            IsBackendLoggedIn = true;
            isAuthRequestInProgress = false;

            LastLoginError = "";

            Debug.Log("[Backend] Login verified. IsGuestAccount = " + IsGuestAccount);

            OnBackEndLogin.OnNext(true);
        });
    }

    public void LoadAll()
    {
        saveRequestVersion++;
        saveInProgress = false;
        saveRequested = false;
        retrySaveAt = 0f;
        pendingSaveInProgress = null;
        gameDataLoadVersion++;
        loadedGameData.Clear();
        foreach( EGameData e in RequiredGameData )
            Load(e);
    }

    public void Load(EGameData eGameData)
    {
        if( eGameData == EGameData.TownInfo )
        {
            Debug.LogError( "[Backend] 사용하지 않는 TownInfo 테이블 요청입니다. 경영 데이터는 BuildingInfo를 사용합니다." );
            OnLoadGameDataFailed.OnNext( eGameData );
            return;
        }

        int loadVersion = gameDataLoadVersion;
        SendQueue.Enqueue(Backend.GameData.GetMyData, eGameData.ToString(), new Where(), 1, bro =>
        {
            if( loadVersion != gameDataLoadVersion )
                return;

            if( bro == null || !bro.IsSuccess() )
            {
                Debug.LogError($"[Backend] GetMyData fail: {eGameData} / {bro}");
                OnLoadGameDataFailed.OnNext( eGameData );
                return;
            }

            JsonData response = bro.GetFlattenJSON();
            if( response == null || response.IsObject == false || response.ContainsKey( "rows" ) == false || response[ "rows" ] == null || response[ "rows" ].IsArray == false )
            {
                Debug.LogError( $"[Backend] Game data response has no valid rows. Table: {eGameData}" );
                OnLoadGameDataFailed.OnNext( eGameData );
                return;
            }
            JsonData rows = response[ "rows" ];

            if (rows.Count <= 0)
            {
                if (eGameData == EGameData.BuildingInfo)
                {
                    buildingSaveRequiresMigration = false;
                    UserManager.Ins.LoadBuildingInfo(null);
                }
                if (eGameData == EGameData.UserInfo)
                    UserManager.Ins.LoadCollectionInfo(UserManager.Ins.userInfo, false);

                var insertParam = GetParamGameData(eGameData);
                SendQueue.Enqueue(Backend.GameData.Insert, eGameData.ToString(), insertParam, insertCallback =>
                {
                    if( loadVersion != gameDataLoadVersion )
                        return;

                    if( insertCallback == null || !insertCallback.IsSuccess() )
                    {
                        Debug.LogError($"[Backend] Insert fail: {eGameData} / {insertCallback}");
                        OnLoadGameDataFailed.OnNext( eGameData );
                        return;
                    }

                    CacheSnapshot(eGameData);
                    NotifyGameDataLoaded( eGameData );
                    Debug.Log($"[Backend] Insert Done: {eGameData}");
                });

                return;
            }

            if( rows[ 0 ] == null || rows[ 0 ].IsObject == false )
            {
                Debug.LogError( $"[Backend] Game data row is invalid. Table: {eGameData}" );
                OnLoadGameDataFailed.OnNext( eGameData );
                return;
            }

            ApplyLoadedData(eGameData, rows[0]);
            CacheSnapshot(eGameData);

            NotifyGameDataLoaded( eGameData );
            Debug.Log($"[Backend] Load Done: {eGameData}");
        });
    }

    private void ApplyLoadedData(EGameData eGameData, JsonData row0)
    {
        string json = row0.ToJson();

        switch (eGameData)
        {
            case EGameData.UserInfo:
            {
                var data = JsonConvert.DeserializeObject<PuserInfo>(json);
                UserManager.Ins.LoadCollectionInfo(data, true);
                userInfo = UserManager.Ins.userInfo;
            }
            break;

            case EGameData.DungeonInfo:
            {
                var data = JsonConvert.DeserializeObject<PDungeonInfo>(json);
                UserManager.Ins.dungeonInfo = data;
                dungeonInfo = data;
            }
            break;

            case EGameData.EquipInfo:
            {
                var data = Newtonsoft.Json.JsonConvert.DeserializeObject<PEquipInfo>( json );
                UserManager.Ins.equipInfo = data ?? new PEquipInfo();
                equipInfo = CloneUtil.DeepClone( UserManager.Ins.equipInfo );
            }
            break;

            case EGameData.BuildingInfo:
                UserManager.Ins.LoadBuildingInfo(ReadBuildingInfo(json));
                break;

        }
    }

    private PBuildingInfo ReadBuildingInfo(string json)
    {
        var row = Newtonsoft.Json.Linq.JObject.Parse(json);
        var data = row.ToObject<PBuildingInfo>();
        buildingSaveRequiresMigration = false;
        if (data.UnlockedStands == null && row["UnlockedStandIds"] is Newtonsoft.Json.Linq.JArray oldIds)
        {
            buildingSaveRequiresMigration = true;
            data.UnlockedStands = new Dictionary<string, int>();
            foreach (var id in oldIds)
                if (int.TryParse(id.ToString(), out int standId) && standId > 0)
                    data.UnlockedStands[PBuildingInfo.GetKey(standId)] = 1;
        }
        return data;
    }

    public void SaveData()
    {
        TrySaveCheckpoint();
    }

    // 서버 응답이 아니라 재접속 복구가 가능한 로컬 기록의 성공 여부다.
    public bool TrySaveCheckpoint()
    {
        if( IsBackendLoggedIn == false || IsGameDataReady == false )
        {
            saveRequested = true;
            return false;
        }

        var user = UserManager.Ins;
        if( user == null || user.userInfo == null || user.equipInfo == null || user.buildingInfo == null || user.dungeonInfo == null )
        {
            OnSaveFailed( "[Backend] 저장할 사용자 데이터가 준비되지 않았습니다." );
            return false;
        }
        user.CaptureBuildingInfo();
        if( TryPersistPendingSave( out PendingSaveData pendingSave ) == false )
            return false;

        if( saveInProgress || Time.realtimeSinceStartup < retrySaveAt )
        {
            saveRequested = true;
            return true;
        }

        saveRequested = false;
        var transactions = new List<TransactionValue>();
        var acknowledge = new List<Action>();

        if (user.userInfo.IsDifferent(userInfo))
        {
            var snapshot = CloneUtil.DeepClone(user.userInfo);
            transactions.Add(TransactionValue.SetUpdate(nameof(EGameData.UserInfo), new Where(), snapshot.FormatJsonData()));
            acknowledge.Add(() => userInfo = snapshot);
        }

        if (user.dungeonInfo.IsDifferent(dungeonInfo))
        {
            var snapshot = CloneUtil.DeepClone(user.dungeonInfo);
            transactions.Add(TransactionValue.SetUpdate(nameof(EGameData.DungeonInfo), new Where(), snapshot.FormatJsonData()));
            acknowledge.Add(() => dungeonInfo = snapshot);
        }

        if (user.equipInfo.IsDifferent(equipInfo))
        {
            var snapshot = CloneUtil.DeepClone(user.equipInfo);
            transactions.Add(TransactionValue.SetUpdate(nameof(EGameData.EquipInfo), new Where(), snapshot.FormatJsonData()));
            acknowledge.Add(() => equipInfo = snapshot);
        }

        string buildingJson = Newtonsoft.Json.JsonConvert.SerializeObject(user.buildingInfo);
        if (buildingSaveRequiresMigration || buildingJson != savedBuildingInfo)
        {
            var snapshot = Newtonsoft.Json.JsonConvert.DeserializeObject<PBuildingInfo>(buildingJson);
            transactions.Add(TransactionValue.SetUpdate(nameof(EGameData.BuildingInfo), new Where(), snapshot.FormatJsonData()));
            acknowledge.Add(() =>
            {
                savedBuildingInfo = buildingJson;
                buildingSaveRequiresMigration = false;
            });
        }

        if (transactions.Count == 0)
        {
            ClearPendingSave( pendingSave.id );
            return true;
        }

        saveInProgress = true;
        pendingSaveInProgress = pendingSave;
        saveStartedAt = Time.realtimeSinceStartup;
        int requestVersion = ++saveRequestVersion;
        try
        {
            SendQueue.Enqueue(Backend.GameData.TransactionWriteV2, transactions, callback =>
            {
                if( requestVersion != saveRequestVersion )
                    return;

                saveInProgress = false;
                if( callback == null || callback.IsSuccess() == false )
                {
                    OnSaveFailed( "[Backend] Save(TransactionWriteV2) fail: " + callback );
                    return;
                }

                LastSaveError = "";
                foreach( var markSaved in acknowledge )
                    markSaved();
                pendingSaveInProgress = null;
                ClearPendingSave( pendingSave.id );
            });
        }
        catch( Exception exception )
        {
            OnSaveFailed( "[Backend] Save request exception: " + exception );
        }
        return true;
    }

    void OnSaveFailed( string message )
    {
        saveRequestVersion++;
        saveInProgress = false;
        LastSaveError = message;
        retrySaveAt = Time.realtimeSinceStartup + 3f;
        saveRequested = true;
        Debug.LogError( message );
    }

    private void Update()
    {
        if( saveInProgress && Time.realtimeSinceStartup - saveStartedAt >= SAVE_RESPONSE_TIMEOUT )
            OnSaveFailed( "[Backend] Save response timed out. Retrying the latest snapshot." );

        if (saveRequested && IsBackendLoggedIn && IsGameDataReady && !saveInProgress &&
            Time.realtimeSinceStartup >= retrySaveAt)
            SaveData();
    }

    private void CacheSnapshot(EGameData eGameData)
    {
        switch (eGameData)
        {
            case EGameData.UserInfo:
                userInfo = CloneUtil.DeepClone(UserManager.Ins.userInfo);
                break;

            case EGameData.DungeonInfo:
                dungeonInfo = CloneUtil.DeepClone(UserManager.Ins.dungeonInfo);
                break;

            case EGameData.EquipInfo:
                equipInfo = CloneUtil.DeepClone(UserManager.Ins.equipInfo);
                break;

            case EGameData.BuildingInfo:
                savedBuildingInfo = Newtonsoft.Json.JsonConvert.SerializeObject(UserManager.Ins.buildingInfo);
                break;
        }
        loadedGameData.Add( eGameData );
    }

    private Param GetParamGameData(EGameData eGameData)
    {
        switch (eGameData)
        {
            case EGameData.UserInfo:
                return UserManager.Ins.userInfo.FormatJsonData();

            case EGameData.DungeonInfo:
                return UserManager.Ins.dungeonInfo.FormatJsonData();
            case EGameData.BuildingInfo:
                return UserManager.Ins.buildingInfo.FormatJsonData();

            case EGameData.EquipInfo:
                return UserManager.Ins.equipInfo.FormatJsonData();
        }

        Debug.LogError($"[Backend] GetParamGameData Error: {eGameData}");
        return new Param();
    }


    //수정해야하는 함수들 모아놓은 곳
    public void LoadAllChartData()
    {
        bool isSuccess = true;

        isSuccess &= LoadFishChart();
        isSuccess &= LoadItemDataTable();
        isSuccess &= LoadStandChart();
        isSuccess &= LoadEquipmentChart();
        isSuccess &= LoadIngredientChart();
        isSuccess &= LoadStandRecipeChart();
        isSuccess &= LoadStandRecipeInputChart();
        isSuccess &= LoadDisplayStandChart();
        isSuccess &= LoadStoreDataChart();
        isSuccess &= LoadEmployeeRouteDataChart();
        isSuccess &= LoadQuestDataChar();
        isSuccess &= LoadStringChart();
        OnLoadAllChartData.OnNext(isSuccess);
    }



    //수정해야하는 함수들 모아놓은 곳
    private bool LoadStandRecipeInputChart()
    {
        standRecipeInputDatas.Clear();
        JsonData rows = GetChartRows(standRecipeInputChartFileId, "StandRecipeInputData");
        if (rows == null)
        {
            OnLoadChartItem.OnNext(false);
            return false;
        }
        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            StandRecipeInputData data = new StandRecipeInputData();
            data.recipeId = GetInt(row, "RecipeId");
            data.inputItemId1 = GetInt(row, "InputItemId1");
            data.inputItemId2 = GetInt(row, "InputItemId2");
            data.inputCount = GetInt(row, "InputCount");
            standRecipeInputDatas.Add(data);

        }

        JsonManager.Ins.SetJson<StandRecipeInputData>(standRecipeInputDatas);
        Debug.Log($"[Backend] StandRecipeInput chart load success : {standRecipeInputDatas.Count}");
        return true;
    }

    private bool LoadStandRecipeChart()
    {
        standRecipeDatas.Clear();
        JsonData rows = GetChartRows(standRecipeChartFileId, "StandRecipeData");
        if (rows == null)
        {
            OnLoadChartItem.OnNext(false);
            return false;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            StandRecipeData data = new StandRecipeData();

            data.standId = GetInt(row, "StandId");
            data.recipeId = GetInt(row, "RecipeId");
            data.ProcessTime = GetInt(row, "ProcessTime");
            data.outputItemId = GetInt(row, "OutputItemId");
            data.outputCount = GetInt(row, "OutputCount");
            standRecipeDatas.Add(data);
        }

        JsonManager.Ins.SetJson<StandRecipeData>(standRecipeDatas);
        Debug.Log($"[Backend] StandRecipe chart load success : {standRecipeDatas.Count}");
        return true;
    }

    private bool LoadItemDataTable()
    {
        itemDataTables.Clear();

        JsonData rows = GetChartRows(itemDataTableChartFileId, "ItemDataTable");
        if (rows == null)
        {
            OnLoadChartItem.OnNext(false);
            return false;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            ItemDataTable data = new ItemDataTable();

            data.itemId = GetInt(row, "ItemId");
            data.name = GetString(row, "Name");
            data.itemType1 = GetInt(row, "ItemType1");
            data.itemType2 = GetInt(row, "ItemType2");

            itemDataTables.Add(data);
        }

        JsonManager.Ins.SetJson<ItemDataTable>(itemDataTables);
        OnLoadChartItem.OnNext(true);

        Debug.Log($"[Backend] ItemDataTable chart load success : {itemDataTables.Count}");
        return true;
    }

    private bool LoadFishChart()
    {
        fishDatas.Clear();

        JsonData rows = GetChartRows(fishChartFileId, "Fish");
        if (rows == null)
            return false;

        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            FishData data = new FishData();

            data.fishId = GetInt(row, "FishId");
            data.name = GetString(row, "Name");
            data.hp = GetFloat(row, "Hp");
            data.attackDamage = GetFloat(row, "AttackDamage");
            data.attackSpeed = GetFloat(row, "AttackSpeed");
            data.attackRange = GetFloat(row, "AttackRange");
            data.moveSpeed = GetFloat(row, "MoveSpeed");
            data.weight = GetFloat(row, "Weight");
            data.isAttack = GetBool(row, "IsAttack");
            data.detectionRange = GetFloat(row, "DetectionRange");
            data.minDepth = GetFloat(row, "MinDepth");
            data.maxDepth = GetFloat(row, "MaxDepth");

            fishDatas.Add(data);
        }

        JsonManager.Ins.SetJson<FishData>(fishDatas);
        Debug.Log($"[Backend] Fish chart load success : {fishDatas.Count}");
        return true;
    }

    private bool LoadStandChart()
    {
        standDatas.Clear();

        JsonData rows = GetChartRows(standChartFileId, "Stand");
        if (rows == null)
            return false;

        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            StandData data = new StandData();

            data.standId = GetInt(row, "StandId");
            data.name = GetString(row, "Name");
            data.standType1 = GetInt(row, "StandType1");
            data.standType2 = GetInt(row, "StandType2");
            data.cost = GetInt(row, "Cost");
            data.stage = GetInt(row, "Stage");

            standDatas.Add(data);
        }

        JsonManager.Ins.SetJson<StandData>(standDatas);
        Debug.Log($"[Backend] Stand chart load success : {standDatas.Count}");
        return true;
    }

    private bool LoadEquipmentChart()
    {
        equipmentDatas.Clear();

        JsonData rows = GetChartRows(equipmentChartFileId, "Equipment");
        if (rows == null)
            return false;

        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            EquipmentData data = new EquipmentData();

            data.equipmentId = GetInt(row, "equipmentId");
            data.name = GetString(row, "Name");
            data.equipmentType = GetString(row, "EquipmentType");

            equipmentDatas.Add(data);
        }

        JsonManager.Ins.SetJson<EquipmentData>(equipmentDatas);
        Debug.Log($"[Backend] Equipment chart load success : {equipmentDatas.Count}");
        return true;
    }

    private bool LoadIngredientChart()
    {
        ingredientDatas.Clear();

        JsonData rows = GetChartRows(ingredientChartFileId, "Ingredient");
        if (rows == null)
            return false;

        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            IngredientData data = new IngredientData();

            data.ingredientId = GetInt(row, "IngredientId");
            data.name = GetString(row, "Name");
            data.cost = GetInt(row, "Cost");

            ingredientDatas.Add(data);
        }

        JsonManager.Ins.SetJson<IngredientData>(ingredientDatas);
        Debug.Log($"[Backend] Ingredient chart load success : {ingredientDatas.Count}");
        return true;
    }

    bool LoadDisplayStandChart()
    {
        displayStandDatas.Clear();
        JsonData rows = GetChartRows(displayStandChartFileId, "DisplayStand");
        if (rows == null)
            return false;
        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            DisplayStandData data = new DisplayStandData();
            data.dpStandId = GetInt(row, "DPStandId");
            data.standId = GetInt(row, "StandId");
            data.grade = GetInt(row, "Grade");
            data.stackCount = GetInt(row, "StackCount");
            data.sellingitem = GetInt(row, "SellingItem");
            displayStandDatas.Add(data);
        }
        JsonManager.Ins.SetJson<DisplayStandData>(displayStandDatas);
        Debug.Log($"[Backend] DisplayStand chart load success : {displayStandDatas.Count}");
        return true;
    }

    bool LoadStoreDataChart()
    {
        storeDatas.Clear();
        JsonData rows = GetChartRows(storeDataId, "storeDatas");
        if (rows == null)
            return false;
        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            StoreData data = new StoreData();
            data.storeId = GetInt(row, "storeId");
            data.storeType = GetInt(row, "storeType");
            data.targetId = GetInt(row, "targetId");
            data.sellCost = GetInt(row, "sellCost");
            storeDatas.Add(data);
        }
        JsonManager.Ins.SetJson<StoreData>(storeDatas);
        Debug.Log($"[Backend] DisplayStand chart load success : {storeDatas.Count}");
        return true;
    }

    bool LoadEmployeeRouteDataChart()
    {
        employeeRouteDatas.Clear();
        JsonData rows = GetChartRows(employeeRouteDataID, "employeeRouteDatas");
        if (rows == null)
            return false;
        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            EmployeeRouteData data = new EmployeeRouteData();
            data.RouteID = GetInt(row, "RouteID");
            data.EmployeeType= GetInt(row, "EmployeeType");
            data.SourceStandID = GetInt(row, "SourceStandID");
            data.TargetStandID = GetInt(row, "TargetStandID");
            data.ItmeID = GetInt(row, "ItmeID");
            employeeRouteDatas.Add(data);
        }
        JsonManager.Ins.SetJson<EmployeeRouteData>(employeeRouteDatas);
        Debug.Log($"[Backend] DisplayStand chart load success : {employeeRouteDatas.Count}");
        return true;
    }

    bool LoadQuestDataChar()
    {
        questDatas.Clear();
        JsonData rows = GetChartRows(questDataId, "questDatas");
        if (rows == null)
            return false;
        for (int i = 0; i < rows.Count; i++)
        {
            JsonData row = rows[i];
            QuestData data = new QuestData();
            data.QuestID = GetInt(row, "QuestID");
            data.CollectionType1 = GetInt(row, "CollectionType1");
            data.CollectionType2 = GetInt(row, "CollectionType2");
            data.CollectionType3 = GetInt( row, "CollectionType3", 0 );
            data.Value = GetInt(row, "Value");
            data.InVaccum = GetInt(row, "InVaccum");
            data.RewardType1 = GetInt(row, "RewardType1");
            data.RewardType2 = GetInt(row, "RewardType2");
            data.RewardCount = GetInt(row, "RewardCount");
            questDatas.Add(data);
        }
        if( UserManager.Ins.LoadMainQuestData( questDatas ) == false )
            return false;

        JsonManager.Ins.SetJson<QuestData>( questDatas );
        Debug.Log( $"[Backend] QuestData chart load success : {questDatas.Count}" );
        return true;
    }

    bool LoadStringChart()
    {
        if( string.IsNullOrEmpty( stringChartFileId ) )
            return true;

        JsonData rows = GetChartRows( stringChartFileId, "stringJson" );
        if( rows == null )
            return false;

        List<stringJson> stringDatas = new List<stringJson>();
        for( int i = 0; i < rows.Count; i++ )
        {
            JsonData row = rows[ i ];
            stringJson data = new stringJson()
            {
                stringID = GetInt( row, "stringID" ),
                KR = GetStringChartValue( row, "KR", "korean", "한국어" ),
                EN = GetStringChartValue( row, "EN", "english", "영어" ),
                CH = GetStringChartValue( row, "CH", "chinese", "중국어" ),
                JP = GetStringChartValue( row, "JP", "japanese", "일본어" )
            };

            if( string.IsNullOrWhiteSpace( data.KR ) )
            {
                List<string> columns = new List<string>();
                if( row != null && row.IsObject )
                {
                    foreach( string column in row.Keys )
                    {
                        columns.Add( column );
                    }
                }
                Debug.LogError( $"[Backend] stringJson 필수 KR 값이 없거나 비어 있습니다. FileID: {stringChartFileId}, StringID: {data.stringID}, Columns: {string.Join( ", ", columns )}. 뒤끝에서 적용한 차트 파일과 stringChartFileId를 확인해주세요." );
                return false;
            }

            stringDatas.Add( data );
        }

        if( UserManager.Ins.LoadStringData( stringDatas ) == false )
            return false;

        JsonManager.Ins.SetJson<stringJson>( stringDatas );
        return true;
    }

    private static string GetStringChartValue( JsonData row, string column, string legacyColumn, string legacyKoreanColumn )
    {
        if( row == null || row.IsObject == false )
            return "";

        // 현재 열을 우선하며, 열 이름 변경 전 업로드된 차트도 읽는다.
        string[] candidates = { column, legacyColumn, legacyKoreanColumn };
        foreach( string candidate in candidates )
        {
            if( row.ContainsKey( candidate ) )
                return row[ candidate ]?.ToString() ?? "";

            foreach( string key in row.Keys )
            {
                string normalizedKey = key.Trim().TrimStart( '\uFEFF' );
                if( string.Equals( normalizedKey, candidate, StringComparison.OrdinalIgnoreCase ) )
                    return row[ key ]?.ToString() ?? "";
            }
        }

        return "";
    }

    private JsonData GetChartRows(string chartFileId, string chartName)
    {
        if (string.IsNullOrEmpty(chartFileId))
        {
            Debug.LogError($"[Backend] {chartName} chart file id is empty");
            return null;
        }

        BackendReturnObject bro = Backend.Chart.GetChartContents(chartFileId);

        if (bro == null)
        {
            Debug.LogError($"[Backend] {chartName} chart bro is null");
            return null;
        }

        if (!bro.IsSuccess())
        {
            Debug.LogError($"[Backend] {chartName} chart load fail : {bro}");
            return null;
        }

        JsonData rows = bro.FlattenRows();
        if (rows == null)
        {
            Debug.LogError($"[Backend] {chartName} chart rows is null");
            return null;
        }

        return rows;
    }

    private string GetString(JsonData row, string key, string defaultValue = "")
    {
        if (row == null || !row.ContainsKey(key) || row[key] == null)
            return defaultValue;

        return row[key].ToString();
    }

    private int GetInt(JsonData row, string key, int defaultValue = 0)
    {
        if (row == null || !row.ContainsKey(key) || row[key] == null)
            return defaultValue;

        int value;
        if (int.TryParse(row[key].ToString(), out value))
            return value;

        float floatValue;
        if (float.TryParse(row[key].ToString(), out floatValue))
            return Mathf.RoundToInt(floatValue);

        return defaultValue;
    }

    private float GetFloat(JsonData row, string key, float defaultValue = 0f)
    {
        if (row == null || !row.ContainsKey(key) || row[key] == null)
            return defaultValue;

        float value;
        if (float.TryParse(row[key].ToString(), out value))
            return value;

        return defaultValue;
    }

    private bool GetBool(JsonData row, string key, bool defaultValue = false)
    {
        if (row == null || !row.ContainsKey(key) || row[key] == null)
            return defaultValue;

        bool value;
        if (bool.TryParse(row[key].ToString(), out value))
            return value;

        int intValue;
        if (int.TryParse(row[key].ToString(), out intValue))
            return intValue != 0;

        return defaultValue;
    }
}
