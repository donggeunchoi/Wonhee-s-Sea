// stringJson 엑셀과 같은 카탈로그에서 생성한 기본값. 뒤끝 데이터가 우선한다.
public static class StringID
{
    public const int ITEM_NAME_OFFSET = 100000;
    public const int STAND_NAME_OFFSET = 200000;
    public const int SHOP = 1;
    public const int TOWN = 2;
    public const int SEA = 3;
    public const int SETTINGS = 4;
    public const int CLOSE = 5;
    public const int CONFIRM = 6;
    public const int CANCEL = 7;
    public const int QUEST_COMPLETE = 8;
    public const int QUEST_MULTILINE = 9;
    public const int ALL_SUSHI = 1007;
    public const int GAME_TITLE = 10;
    public const int GUEST_LOGIN = 11;
    public const int GOOGLE = 12;
    public const int LANGUAGE = 13;
    public const int KOREAN = 14;
    public const int ENGLISH = 15;
    public const int CHINESE = 16;
    public const int JAPANESE = 17;
    public const int GRAPHICS = 18;
    public const int SERVICE = 19;
    public const int ACCOUNT = 20;
    public const int BGM = 21;
    public const int SFX = 22;
    public const int FRAME_LIMIT = 23;
    public const int FPS30 = 24;
    public const int FPS60 = 25;
    public const int TERMS = 26;
    public const int PRIVACY = 27;
    public const int CONTACT = 28;
    public const int GAME_VERSION = 29;
    public const int NICKNAME = 30;
    public const int ACCOUNT_ID = 31;
    public const int COPY = 32;
    public const int OPEN = 33;
    public const int MUTE = 34;
    public const int UNMUTE = 35;
    public const int NO_NICKNAME = 36;
    public const int NO_ACCOUNT_ID = 37;
    public const int MATERIAL = 38;
    public const int EQUIPMENT = 39;
    public const int EMPLOYEE = 40;
    public const int SKIN = 41;
    public const int GOLD = 42;
    public const int DIA = 43;
    public const int ENCHANT = 44;
    public const int BUY = 45;
    public const int EQUIPPED = 48;
    public const int DESCRIPTION = 50;
    public const int EFFECTS = 51;
    public const int EFFECT_NAME = 52;
    public const int UPGRADE = 53;
    public const int UPGRADE_BUTTON = 54;
    public const int EQUIP = 55;
    public const int UNEQUIP = 56;
    public const int REQUIRED_MATERIALS = 57;
    public const int UPGRADE_INFO = 58;
    public const int UPGRADE_HELP = 59;
    public const int DIVE_RESULT = 60;
    public const int CAUGHT_FISH = 61;
    public const int TOTAL_WEIGHT = 62;
    public const int RETURN_TOWN = 63;
    public const int ATTACK = 64;
    public const int OXYGEN_SYMBOL = 65;
    public const int ENTER_DUNGEON = 70;
    public const int ENTER_TOWN = 71;
    public const int UNLOCK_STAND = 72;
    public const int UNLOCK_NAME = 73;
    public const int GOLD_GET = 74;
    public const int DIA_GET = 75;
    public const int RATING_GET = 76;
    public const int CATCH_RETURN = 77;
    public const int PRODUCE = 78;
    public const int ACQUIRE = 79;
    public const int BOOT_INIT = 80;
    public const int BOOT_FAIL = 81;
    public const int STILL_INIT = 82;
    public const int GOOGLE_DEVICE = 83;
    public const int GOOGLE_LOGIN = 84;
    public const int GUEST_PROGRESS = 85;
    public const int LOGIN_ERROR = 86;
    public const int LOGIN_FAILED = 87;
    public const int DATA_LOAD_ERROR = 88;
    public const int USERDATA_FAILED = 89;
    public const int CHART_FAILED = 90;
    public const int USERDATA_PROGRESS = 91;
    public const int CHART_LOADING = 92;
    public const int LOADING_PROGRESS = 93;
    public const int NO_SCENE = 94;
    public const int MISSING_SCENE = 95;
    public const int LOAD_DONE = 96;
    public const int SCENE_FAILED = 97;
    public const int RETRY = 98;
    public const int UNLOCK_BUTTON = 99;
    public const int QUEST_PROGRESS = 200;
    public const int LEVEL = 201;
    public const int OWNED_COUNT = 202;
    public const int UPGRADE_LEVEL = 203;
    public const int FISH_COUNT = 204;
    public const int WEIGHT = 205;
    public const int RATIO = 206;
    public const int DEPTH = 207;
    public const int CATCH_WEIGHT = 208;
    public const int PERCENT = 209;
    public const int STOCK = 210;
    public const int TOTAL_COUNT = 211;
    public const int STATIC_500 = 500;
    public const int STATIC_501 = 501;
    public const int STATIC_502 = 502;
    public const int STATIC_503 = 503;
    public const int STATIC_504 = 504;
    public const int STATIC_505 = 505;
    public const int STATIC_506 = 506;
    public const int STATIC_507 = 507;

    public static string GetDefault( int stringID, ELanguage language = ELanguage.Korean )
    {
        switch( stringID )
        {
            case 99:
                return language == ELanguage.English ? "Unlock" : language == ELanguage.Chinese ? "解锁" : language == ELanguage.Japanese ? "解放する" : "해금하기";
            case 1:
                return language == ELanguage.English ? "Shop" : language == ELanguage.Chinese ? "商店" : language == ELanguage.Japanese ? "ショップ" : "상점";
            case 2:
                return language == ELanguage.English ? "Town" : language == ELanguage.Chinese ? "城镇" : language == ELanguage.Japanese ? "タウン" : "타운";
            case 3:
                return language == ELanguage.English ? "Sea" : language == ELanguage.Chinese ? "海洋" : language == ELanguage.Japanese ? "海" : "바다";
            case 4:
                return language == ELanguage.English ? "Settings" : language == ELanguage.Chinese ? "设置" : language == ELanguage.Japanese ? "設定" : "설정";
            case 5:
                return language == ELanguage.English ? "Close" : language == ELanguage.Chinese ? "关闭" : language == ELanguage.Japanese ? "閉じる" : "닫기";
            case 6:
                return language == ELanguage.English ? "Confirm" : language == ELanguage.Chinese ? "确认" : language == ELanguage.Japanese ? "確認" : "확인";
            case 7:
                return language == ELanguage.English ? "Cancel" : language == ELanguage.Chinese ? "取消" : language == ELanguage.Japanese ? "キャンセル" : "취소";
            case 8:
                return language == ELanguage.English ? "Main quests complete" : language == ELanguage.Chinese ? "主线任务已完成" : language == ELanguage.Japanese ? "メインクエスト完了" : "메인 퀘스트 완료";
            case 9:
                return language == ELanguage.English ? "{0}\n{1} / {2}" : language == ELanguage.Chinese ? "{0}\n{1} / {2}" : language == ELanguage.Japanese ? "{0}\n{1} / {2}" : "{0}\n{1} / {2}";
            case 10:
                return language == ELanguage.English ? "Wonhee’s Sea" : language == ELanguage.Chinese ? "元熙之海" : language == ELanguage.Japanese ? "ウォニの海" : "원희의 바다";
            case 11:
                return language == ELanguage.English ? "Guest login" : language == ELanguage.Chinese ? "游客登录" : language == ELanguage.Japanese ? "ゲストログイン" : "게스트 로그인";
            case 12:
                return language == ELanguage.English ? "Google" : language == ELanguage.Chinese ? "Google" : language == ELanguage.Japanese ? "Google" : "Google";
            case 13:
                return language == ELanguage.English ? "Language" : language == ELanguage.Chinese ? "语言" : language == ELanguage.Japanese ? "言語" : "언어";
            case 14:
                return language == ELanguage.English ? "Korean" : language == ELanguage.Chinese ? "韩语" : language == ELanguage.Japanese ? "韓国語" : "한국어";
            case 15:
                return language == ELanguage.English ? "English" : language == ELanguage.Chinese ? "英语" : language == ELanguage.Japanese ? "英語" : "영어";
            case 16:
                return language == ELanguage.English ? "Chinese" : language == ELanguage.Chinese ? "中文" : language == ELanguage.Japanese ? "中国語" : "중국어";
            case 17:
                return language == ELanguage.English ? "Japanese" : language == ELanguage.Chinese ? "日语" : language == ELanguage.Japanese ? "日本語" : "일본어";
            case 18:
                return language == ELanguage.English ? "Graphics" : language == ELanguage.Chinese ? "画面" : language == ELanguage.Japanese ? "グラフィック" : "그래픽";
            case 19:
                return language == ELanguage.English ? "Support" : language == ELanguage.Chinese ? "支持" : language == ELanguage.Japanese ? "サポート" : "고객 지원";
            case 20:
                return language == ELanguage.English ? "Account" : language == ELanguage.Chinese ? "账户" : language == ELanguage.Japanese ? "アカウント" : "계정";
            case 21:
                return language == ELanguage.English ? "Music" : language == ELanguage.Chinese ? "音乐" : language == ELanguage.Japanese ? "BGM" : "배경음";
            case 22:
                return language == ELanguage.English ? "Sound effects" : language == ELanguage.Chinese ? "音效" : language == ELanguage.Japanese ? "効果音" : "효과음";
            case 23:
                return language == ELanguage.English ? "Frame rate" : language == ELanguage.Chinese ? "帧率" : language == ELanguage.Japanese ? "フレームレート" : "프레임 제한";
            case 24:
                return language == ELanguage.English ? "30 FPS" : language == ELanguage.Chinese ? "30 FPS" : language == ELanguage.Japanese ? "30 FPS" : "30 FPS";
            case 25:
                return language == ELanguage.English ? "60 FPS" : language == ELanguage.Chinese ? "60 FPS" : language == ELanguage.Japanese ? "60 FPS" : "60 FPS";
            case 26:
                return language == ELanguage.English ? "Terms of service" : language == ELanguage.Chinese ? "服务条款" : language == ELanguage.Japanese ? "利用規約" : "이용약관";
            case 27:
                return language == ELanguage.English ? "Privacy policy" : language == ELanguage.Chinese ? "隐私政策" : language == ELanguage.Japanese ? "プライバシーポリシー" : "개인정보 처리방침";
            case 28:
                return language == ELanguage.English ? "Contact support" : language == ELanguage.Chinese ? "联系客服" : language == ELanguage.Japanese ? "お問い合わせ" : "고객 문의";
            case 29:
                return language == ELanguage.English ? "Game version" : language == ELanguage.Chinese ? "游戏版本" : language == ELanguage.Japanese ? "ゲームバージョン" : "게임 버전";
            case 30:
                return language == ELanguage.English ? "Nickname" : language == ELanguage.Chinese ? "昵称" : language == ELanguage.Japanese ? "ニックネーム" : "닉네임";
            case 31:
                return language == ELanguage.English ? "Account ID" : language == ELanguage.Chinese ? "账户 ID" : language == ELanguage.Japanese ? "アカウント ID" : "계정 ID";
            case 32:
                return language == ELanguage.English ? "Copy" : language == ELanguage.Chinese ? "复制" : language == ELanguage.Japanese ? "コピー" : "복사";
            case 33:
                return language == ELanguage.English ? "Open" : language == ELanguage.Chinese ? "打开" : language == ELanguage.Japanese ? "開く" : "열기";
            case 34:
                return language == ELanguage.English ? "Mute" : language == ELanguage.Chinese ? "静音" : language == ELanguage.Japanese ? "ミュート" : "음소거";
            case 35:
                return language == ELanguage.English ? "Unmute" : language == ELanguage.Chinese ? "取消静音" : language == ELanguage.Japanese ? "ミュート解除" : "음 켜기";
            case 36:
                return language == ELanguage.English ? "No nickname" : language == ELanguage.Chinese ? "无昵称" : language == ELanguage.Japanese ? "ニックネーム未設定" : "닉네임 없음";
            case 37:
                return language == ELanguage.English ? "No account ID" : language == ELanguage.Chinese ? "无账户 ID" : language == ELanguage.Japanese ? "アカウント ID なし" : "계정 ID 없음";
            case 38:
                return language == ELanguage.English ? "Materials" : language == ELanguage.Chinese ? "材料" : language == ELanguage.Japanese ? "素材" : "재료";
            case 39:
                return language == ELanguage.English ? "Equipment" : language == ELanguage.Chinese ? "装备" : language == ELanguage.Japanese ? "装備" : "장비";
            case 40:
                return language == ELanguage.English ? "Staff" : language == ELanguage.Chinese ? "员工" : language == ELanguage.Japanese ? "スタッフ" : "직원";
            case 41:
                return language == ELanguage.English ? "Skins" : language == ELanguage.Chinese ? "外观" : language == ELanguage.Japanese ? "スキン" : "스킨";
            case 42:
                return language == ELanguage.English ? "Gold" : language == ELanguage.Chinese ? "金币" : language == ELanguage.Japanese ? "ゴールド" : "골드";
            case 43:
                return language == ELanguage.English ? "Diamonds" : language == ELanguage.Chinese ? "钻石" : language == ELanguage.Japanese ? "ダイヤ" : "다이아";
            case 44:
                return language == ELanguage.English ? "Upgrade stones" : language == ELanguage.Chinese ? "强化石" : language == ELanguage.Japanese ? "強化石" : "강화석";
            case 45:
                return language == ELanguage.English ? "Buy" : language == ELanguage.Chinese ? "购买" : language == ELanguage.Japanese ? "購入" : "구매하기";
            case 46:
                return language == ELanguage.English ? "Item details" : language == ELanguage.Chinese ? "物品信息" : language == ELanguage.Japanese ? "アイテム情報" : "아이템 정보";
            case 47:
                return language == ELanguage.English ? "Category" : language == ELanguage.Chinese ? "物品类别" : language == ELanguage.Japanese ? "種類" : "아이템 종류";
            case 48:
                return language == ELanguage.English ? "Equipped" : language == ELanguage.Chinese ? "已装备" : language == ELanguage.Japanese ? "装備中" : "장착 중";
            case 49:
                return language == ELanguage.English ? "Item name" : language == ELanguage.Chinese ? "物品名称" : language == ELanguage.Japanese ? "アイテム名" : "아이템 이름";
            case 50:
                return language == ELanguage.English ? "Description" : language == ELanguage.Chinese ? "物品说明" : language == ELanguage.Japanese ? "説明" : "아이템 설명";
            case 51:
                return language == ELanguage.English ? "Effects / stats" : language == ELanguage.Chinese ? "效果 / 属性" : language == ELanguage.Japanese ? "効果 / 能力値" : "효과 / 능력치";
            case 52:
                return language == ELanguage.English ? "Effect" : language == ELanguage.Chinese ? "效果" : language == ELanguage.Japanese ? "効果項目" : "효과 항목";
            case 53:
                return language == ELanguage.English ? "Upgrade" : language == ELanguage.Chinese ? "强化" : language == ELanguage.Japanese ? "強化" : "강화";
            case 54:
                return language == ELanguage.English ? "Upgrade" : language == ELanguage.Chinese ? "强化" : language == ELanguage.Japanese ? "強化する" : "강화하기";
            case 55:
                return language == ELanguage.English ? "Equip" : language == ELanguage.Chinese ? "装备" : language == ELanguage.Japanese ? "装備する" : "장착하기";
            case 56:
                return language == ELanguage.English ? "Unequip" : language == ELanguage.Chinese ? "卸下" : language == ELanguage.Japanese ? "装備解除" : "장착 해제";
            case 57:
                return language == ELanguage.English ? "Required materials" : language == ELanguage.Chinese ? "所需材料" : language == ELanguage.Japanese ? "必要素材" : "필요 재료";
            case 58:
                return language == ELanguage.English ? "Upgrading improves item effects." : language == ELanguage.Chinese ? "强化可提升物品效果。" : language == ELanguage.Japanese ? "強化するとアイテムの効果が上がります。" : "강화하면 아이템의 효과가 상승합니다.";
            case 59:
                return language == ELanguage.English ? "Only upgradeable items show this option." : language == ELanguage.Chinese ? "此选项仅适用于可强化的物品。" : language == ELanguage.Japanese ? "強化できるアイテムにのみ表示されます。" : "강화는 강화 가능한 아이템에만 표시됩니다.";
            case 60:
                return language == ELanguage.English ? "Dive results" : language == ELanguage.Chinese ? "潜水结果" : language == ELanguage.Japanese ? "潜水結果" : "잠수 결과";
            case 61:
                return language == ELanguage.English ? "Fish caught" : language == ELanguage.Chinese ? "捕获的鱼" : language == ELanguage.Japanese ? "捕まえた魚" : "잡은 물고기";
            case 62:
                return language == ELanguage.English ? "Total weight" : language == ELanguage.Chinese ? "总重量" : language == ELanguage.Japanese ? "総重量" : "총 무게";
            case 63:
                return language == ELanguage.English ? "Return to town" : language == ELanguage.Chinese ? "返回城镇" : language == ELanguage.Japanese ? "タウンへ戻る" : "타운으로 돌아가기";
            case 64:
                return language == ELanguage.English ? "Attack" : language == ELanguage.Chinese ? "攻击" : language == ELanguage.Japanese ? "攻撃" : "공격";
            case 65:
                return language == ELanguage.English ? "O<sub>2</sub>" : language == ELanguage.Chinese ? "O<sub>2</sub>" : language == ELanguage.Japanese ? "O<sub>2</sub>" : "O<sub>2</sub>";
            case 70:
                return language == ELanguage.English ? "Enter the sea" : language == ELanguage.Chinese ? "进入海洋" : language == ELanguage.Japanese ? "海に入る" : "바다 입장";
            case 71:
                return language == ELanguage.English ? "Enter town" : language == ELanguage.Chinese ? "进入城镇" : language == ELanguage.Japanese ? "タウンに入る" : "타운 입장";
            case 72:
                return language == ELanguage.English ? "Unlock a facility" : language == ELanguage.Chinese ? "解锁设施" : language == ELanguage.Japanese ? "施設を解放する" : "시설 해금";
            case 73:
                return language == ELanguage.English ? "Unlock {0}" : language == ELanguage.Chinese ? "解锁{0}" : language == ELanguage.Japanese ? "{0}を解放する" : "{0} 해금";
            case 74:
                return language == ELanguage.English ? "Earn gold" : language == ELanguage.Chinese ? "获得金币" : language == ELanguage.Japanese ? "ゴールドを獲得する" : "골드 획득";
            case 75:
                return language == ELanguage.English ? "Earn diamonds" : language == ELanguage.Chinese ? "获得钻石" : language == ELanguage.Japanese ? "ダイヤを獲得する" : "다이아 획득";
            case 76:
                return language == ELanguage.English ? "Earn reputation" : language == ELanguage.Chinese ? "获得声望" : language == ELanguage.Japanese ? "評判を獲得する" : "평판 획득";
            case 77:
                return language == ELanguage.English ? "Catch {0} and return" : language == ELanguage.Chinese ? "捕获{0}并返回" : language == ELanguage.Japanese ? "{0}を捕まえて帰還する" : "{0} 잡고 귀환";
            case 78:
                return language == ELanguage.English ? "Make {0}" : language == ELanguage.Chinese ? "制作{0}" : language == ELanguage.Japanese ? "{0}を作る" : "{0} 만들기";
            case 79:
                return language == ELanguage.English ? "Obtain {0}" : language == ELanguage.Chinese ? "获得{0}" : language == ELanguage.Japanese ? "{0}を獲得する" : "{0} 획득";
            case 80:
                return language == ELanguage.English ? "Connecting to the server..." : language == ELanguage.Chinese ? "正在连接服务器…" : language == ELanguage.Japanese ? "サーバーに接続中…" : "백엔드 초기화 중...";
            case 81:
                return language == ELanguage.English ? "Could not connect. Please try again." : language == ELanguage.Chinese ? "连接服务器失败，请重试。" : language == ELanguage.Japanese ? "接続に失敗しました。もう一度お試しください。" : "서버에 연결하지 못했습니다. 다시 시도해주세요.";
            case 82:
                return language == ELanguage.English ? "Still connecting..." : language == ELanguage.Chinese ? "仍在初始化…" : language == ELanguage.Japanese ? "初期化中です…" : "아직 초기화 중입니다...";
            case 83:
                return language == ELanguage.English ? "Google login is available on Android or iOS." : language == ELanguage.Chinese ? "请在 Android 或 iOS 设备上使用 Google 登录。" : language == ELanguage.Japanese ? "Google ログインは Android または iOS 端末でご利用ください。" : "구글 로그인은 Android 또는 iOS 기기에서 테스트해주세요.";
            case 84:
                return language == ELanguage.English ? "Signing in with Google..." : language == ELanguage.Chinese ? "正在通过 Google 登录…" : language == ELanguage.Japanese ? "Google アカウントでログイン中…" : "Google 계정 인증 중...";
            case 85:
                return language == ELanguage.English ? "Signing in as a guest..." : language == ELanguage.Chinese ? "正在以游客身份登录…" : language == ELanguage.Japanese ? "ゲストでログイン中…" : "게스트 로그인 중...";
            case 86:
                return language == ELanguage.English ? "Could not start login. Please try again." : language == ELanguage.Chinese ? "无法开始登录，请重试。" : language == ELanguage.Japanese ? "ログインを開始できません。もう一度お試しください。" : "로그인을 실행할 수 없습니다. 다시 시도해 주세요.";
            case 87:
                return language == ELanguage.English ? "Login failed. Please try again." : language == ELanguage.Chinese ? "登录失败，请重试。" : language == ELanguage.Japanese ? "ログインに失敗しました。もう一度お試しください。" : "로그인에 실패했습니다. 다시 시도해주세요.";
            case 88:
                return language == ELanguage.English ? "Could not load game data." : language == ELanguage.Chinese ? "加载游戏数据时发生错误。" : language == ELanguage.Japanese ? "ゲームデータの読み込み中にエラーが発生しました。" : "데이터 로딩 실행 중 오류가 발생했습니다.";
            case 98:
                return language == ELanguage.English ? "Retry" : language == ELanguage.Chinese ? "重试" : language == ELanguage.Japanese ? "再試行" : "다시 시도";
            case 89:
                return language == ELanguage.English ? "Could not load player data.\nPlease try again." : language == ELanguage.Chinese ? "无法加载玩家数据。\n请重试。" : language == ELanguage.Japanese ? "プレイヤーデータを読み込めません。\nもう一度お試しください。" : "플레이어 데이터를 불러오지 못했습니다.\n다시 시도해주세요.";
            case 90:
                return language == ELanguage.English ? "Could not load game settings. Please try again." : language == ELanguage.Chinese ? "无法加载游戏设置，请重试。" : language == ELanguage.Japanese ? "ゲーム設定を読み込めません。もう一度お試しください。" : "게임 설정을 불러오지 못했습니다. 다시 시도해주세요.";
            case 91:
                return language == ELanguage.English ? "Loading player data ({0}/{1})" : language == ELanguage.Chinese ? "正在加载玩家数据（{0}/{1}）" : language == ELanguage.Japanese ? "プレイヤーデータを読み込み中（{0}/{1}）" : "플레이어 데이터 불러오는 중 ({0}/{1})";
            case 92:
                return language == ELanguage.English ? "Loading game settings..." : language == ELanguage.Chinese ? "正在加载游戏设置…" : language == ELanguage.Japanese ? "ゲーム設定を読み込み中…" : "게임 설정 데이터 불러오는 중...";
            case 93:
                return language == ELanguage.English ? "{0}%\n{1}" : language == ELanguage.Chinese ? "{0}%\n{1}" : language == ELanguage.Japanese ? "{0}%\n{1}" : "{0}%\n{1}";
            case 94:
                return language == ELanguage.English ? "No destination scene is configured." : language == ELanguage.Chinese ? "未设置目标场景。" : language == ELanguage.Japanese ? "移動先のシーンが設定されていません。" : "이동할 게임 씬이 설정되지 않았습니다.";
            case 95:
                return language == ELanguage.English ? "The game scene is unavailable. Please restart." : language == ELanguage.Chinese ? "找不到游戏场景，请重新启动游戏。" : language == ELanguage.Japanese ? "ゲームシーンが見つかりません。再起動してください。" : "게임 씬을 찾을 수 없습니다. 다시 실행해 주세요.";
            case 96:
                return language == ELanguage.English ? "Data loaded" : language == ELanguage.Chinese ? "数据加载完成" : language == ELanguage.Japanese ? "データ読み込み完了" : "데이터 로드 완료";
            case 97:
                return language == ELanguage.English ? "Could not open the game scene." : language == ELanguage.Chinese ? "无法切换游戏场景。" : language == ELanguage.Japanese ? "ゲームシーンへの移動に失敗しました。" : "게임 씬 이동에 실패했습니다.";
            case 200:
                return language == ELanguage.English ? "{0}: {1:0} / {2}" : language == ELanguage.Chinese ? "{0}：{1:0} / {2}" : language == ELanguage.Japanese ? "{0}：{1:0} / {2}" : "{0} : {1:0} / {2}";
            case 201:
                return language == ELanguage.English ? "Lv.{0}" : language == ELanguage.Chinese ? "等级 {0}" : language == ELanguage.Japanese ? "Lv.{0}" : "Lv.{0}";
            case 202:
                return language == ELanguage.English ? "Owned: {0:N0}" : language == ELanguage.Chinese ? "持有 {0:N0} 个" : language == ELanguage.Japanese ? "所持数 {0:N0}" : "보유 {0:N0}개";
            case 203:
                return language == ELanguage.English ? "Lv. {0} → <color=#087BFF>Lv. {1}</color>" : language == ELanguage.Chinese ? "等级 {0} → <color=#087BFF>等级 {1}</color>" : language == ELanguage.Japanese ? "Lv. {0} → <color=#087BFF>Lv. {1}</color>" : "Lv. {0} → <color=#087BFF>Lv. {1}</color>";
            case 204:
                return language == ELanguage.English ? "{0} fish" : language == ELanguage.Chinese ? "{0} 条" : language == ELanguage.Japanese ? "{0}匹" : "{0}마리";
            case 205:
                return language == ELanguage.English ? "{0:0.0} / {1:0.0} kg" : language == ELanguage.Chinese ? "{0:0.0} / {1:0.0} kg" : language == ELanguage.Japanese ? "{0:0.0} / {1:0.0} kg" : "{0:0.0} / {1:0.0} kg";
            case 206:
                return language == ELanguage.English ? "{0:0}/{1:0}" : language == ELanguage.Chinese ? "{0:0}/{1:0}" : language == ELanguage.Japanese ? "{0:0}/{1:0}" : "{0:0}/{1:0}";
            case 207:
                return language == ELanguage.English ? "{0:0} m" : language == ELanguage.Chinese ? "{0:0} 米" : language == ELanguage.Japanese ? "{0:0} m" : "{0:0} m";
            case 208:
                return language == ELanguage.English ? "{0:0.0}/{1:0.0} kg" : language == ELanguage.Chinese ? "{0:0.0}/{1:0.0} kg" : language == ELanguage.Japanese ? "{0:0.0}/{1:0.0} kg" : "{0:0.0}/{1:0.0} kg";
            case 209:
                return language == ELanguage.English ? "{0:0}%" : language == ELanguage.Chinese ? "{0:0}%" : language == ELanguage.Japanese ? "{0:0}%" : "{0:0}%";
            case 210:
                return language == ELanguage.English ? "{0}/{1}" : language == ELanguage.Chinese ? "{0}/{1}" : language == ELanguage.Japanese ? "{0}/{1}" : "{0}/{1}";
            case 211:
                return language == ELanguage.English ? "Total count" : language == ELanguage.Chinese ? "总数量" : language == ELanguage.Japanese ? "総数" : "총 수량";
            case 500:
                return language == ELanguage.English ? "AssembleStand" : language == ELanguage.Chinese ? "AssembleStand" : language == ELanguage.Japanese ? "AssembleStand" : "AssembleStand";
            case 501:
                return language == ELanguage.English ? "Button" : language == ELanguage.Chinese ? "Button" : language == ELanguage.Japanese ? "Button" : "Button";
            case 502:
                return language == ELanguage.English ? "DGScene" : language == ELanguage.Chinese ? "DGScene" : language == ELanguage.Japanese ? "DGScene" : "DGScene";
            case 503:
                return language == ELanguage.English ? "Gold : 00" : language == ELanguage.Chinese ? "Gold : 00" : language == ELanguage.Japanese ? "Gold : 00" : "Gold : 00";
            case 504:
                return language == ELanguage.English ? "New Text" : language == ELanguage.Chinese ? "New Text" : language == ELanguage.Japanese ? "New Text" : "New Text";
            case 505:
                return language == ELanguage.English ? "Normal Depth" : language == ELanguage.Chinese ? "Normal Depth" : language == ELanguage.Japanese ? "Normal Depth" : "Normal Depth";
            case 506:
                return language == ELanguage.English ? "RiceMakeStand" : language == ELanguage.Chinese ? "RiceMakeStand" : language == ELanguage.Japanese ? "RiceMakeStand" : "RiceMakeStand";
            case 507:
                return language == ELanguage.English ? "SaShimiStand" : language == ELanguage.Chinese ? "SaShimiStand" : language == ELanguage.Japanese ? "SaShimiStand" : "SaShimiStand";
            case 1001:
                return language == ELanguage.English ? "Catch mullet" : language == ELanguage.Chinese ? "捕捉鲻鱼" : language == ELanguage.Japanese ? "ボラを捕まえる" : "숭어 잡기";
            case 1002:
                return language == ELanguage.English ? "Catch shrimp" : language == ELanguage.Chinese ? "捕捉虾" : language == ELanguage.Japanese ? "エビを捕まえる" : "새우 잡기";
            case 1003:
                return language == ELanguage.English ? "Catch olive flounder" : language == ELanguage.Chinese ? "捕捉牙鲆" : language == ELanguage.Japanese ? "ヒラメを捕まえる" : "광어 잡기";
            case 1004:
                return language == ELanguage.English ? "Make mullet sushi" : language == ELanguage.Chinese ? "制作鲻鱼寿司" : language == ELanguage.Japanese ? "ボラの寿司を作る" : "숭어초밥 만들기";
            case 1005:
                return language == ELanguage.English ? "Make shrimp sushi" : language == ELanguage.Chinese ? "制作虾寿司" : language == ELanguage.Japanese ? "エビの寿司を作る" : "새우초밥 만들기";
            case 1006:
                return language == ELanguage.English ? "Make olive flounder sushi" : language == ELanguage.Chinese ? "制作牙鲆寿司" : language == ELanguage.Japanese ? "ヒラメの寿司を作る" : "광어초밥 만들기";
            case 1007:
                return language == ELanguage.English ? "Make any sushi" : language == ELanguage.Chinese ? "制作任意寿司" : language == ELanguage.Japanese ? "いずれかの寿司を作る" : "전체 초밥 만들기";
            case 110000:
                return language == ELanguage.English ? "Mullet" : language == ELanguage.Chinese ? "鲻鱼" : language == ELanguage.Japanese ? "ボラ" : "숭어";
            case 110001:
                return language == ELanguage.English ? "Shrimp" : language == ELanguage.Chinese ? "虾" : language == ELanguage.Japanese ? "エビ" : "새우";
            case 110002:
                return language == ELanguage.English ? "Pufferfish" : language == ELanguage.Chinese ? "河豚" : language == ELanguage.Japanese ? "フグ" : "복어";
            case 110003:
                return language == ELanguage.English ? "Mackerel" : language == ELanguage.Chinese ? "鲭鱼" : language == ELanguage.Japanese ? "サバ" : "고등어";
            case 110004:
                return language == ELanguage.English ? "Salmon" : language == ELanguage.Chinese ? "鲑鱼" : language == ELanguage.Japanese ? "サーモン" : "연어";
            case 110005:
                return language == ELanguage.English ? "Anglerfish" : language == ELanguage.Chinese ? "鮟鱇鱼" : language == ELanguage.Japanese ? "チョウチンアンコウ" : "초롱아귀";
            case 110006:
                return language == ELanguage.English ? "Viperfish" : language == ELanguage.Chinese ? "蝰鱼" : language == ELanguage.Japanese ? "ホウライエソ" : "독사고기";
            case 110007:
                return language == ELanguage.English ? "Olive flounder" : language == ELanguage.Chinese ? "牙鲆" : language == ELanguage.Japanese ? "ヒラメ" : "광어";
            case 120000:
                return language == ELanguage.English ? "Mullet sashimi" : language == ELanguage.Chinese ? "鲻鱼刺身" : language == ELanguage.Japanese ? "ボラの刺身" : "숭어회";
            case 120001:
                return language == ELanguage.English ? "Shrimp sashimi" : language == ELanguage.Chinese ? "虾刺身" : language == ELanguage.Japanese ? "エビの刺身" : "새우회";
            case 120002:
                return language == ELanguage.English ? "Pufferfish sashimi" : language == ELanguage.Chinese ? "河豚刺身" : language == ELanguage.Japanese ? "フグの刺身" : "복어회";
            case 120003:
                return language == ELanguage.English ? "Mackerel sashimi" : language == ELanguage.Chinese ? "鲭鱼刺身" : language == ELanguage.Japanese ? "サバの刺身" : "고등어회";
            case 120004:
                return language == ELanguage.English ? "Salmon sashimi" : language == ELanguage.Chinese ? "鲑鱼刺身" : language == ELanguage.Japanese ? "サーモンの刺身" : "연어회";
            case 120005:
                return language == ELanguage.English ? "Anglerfish sashimi" : language == ELanguage.Chinese ? "鮟鱇鱼刺身" : language == ELanguage.Japanese ? "チョウチンアンコウの刺身" : "초롱아귀회";
            case 120006:
                return language == ELanguage.English ? "Viperfish sashimi" : language == ELanguage.Chinese ? "蝰鱼刺身" : language == ELanguage.Japanese ? "ホウライエソの刺身" : "독사고기회";
            case 120007:
                return language == ELanguage.English ? "Olive flounder sashimi" : language == ELanguage.Chinese ? "牙鲆刺身" : language == ELanguage.Japanese ? "ヒラメの刺身" : "광어회";
            case 130000:
                return language == ELanguage.English ? "Mullet sushi" : language == ELanguage.Chinese ? "鲻鱼寿司" : language == ELanguage.Japanese ? "ボラの寿司" : "숭어초밥";
            case 130001:
                return language == ELanguage.English ? "Shrimp sushi" : language == ELanguage.Chinese ? "虾寿司" : language == ELanguage.Japanese ? "エビの寿司" : "새우초밥";
            case 130002:
                return language == ELanguage.English ? "Pufferfish sushi" : language == ELanguage.Chinese ? "河豚寿司" : language == ELanguage.Japanese ? "フグの寿司" : "복어초밥";
            case 130003:
                return language == ELanguage.English ? "Mackerel sushi" : language == ELanguage.Chinese ? "鲭鱼寿司" : language == ELanguage.Japanese ? "サバの寿司" : "고등어초밥";
            case 130004:
                return language == ELanguage.English ? "Salmon sushi" : language == ELanguage.Chinese ? "鲑鱼寿司" : language == ELanguage.Japanese ? "サーモンの寿司" : "연어초밥";
            case 130005:
                return language == ELanguage.English ? "Anglerfish sushi" : language == ELanguage.Chinese ? "鮟鱇鱼寿司" : language == ELanguage.Japanese ? "チョウチンアンコウの寿司" : "초롱아귀초밥";
            case 130006:
                return language == ELanguage.English ? "Viperfish sushi" : language == ELanguage.Chinese ? "蝰鱼寿司" : language == ELanguage.Japanese ? "ホウライエソの寿司" : "독사고기초밥";
            case 130007:
                return language == ELanguage.English ? "Olive flounder sushi" : language == ELanguage.Chinese ? "牙鲆寿司" : language == ELanguage.Japanese ? "ヒラメの寿司" : "광어초밥";
            case 140000:
                return language == ELanguage.English ? "Cooked rice" : language == ELanguage.Chinese ? "米饭" : language == ELanguage.Japanese ? "ご飯" : "지은밥";
            case 150000:
                return language == ELanguage.English ? "Bare hands" : language == ELanguage.Chinese ? "徒手" : language == ELanguage.Japanese ? "素手" : "맨손";
            case 150001:
                return language == ELanguage.English ? "Diving knife" : language == ELanguage.Chinese ? "潜水刀" : language == ELanguage.Japanese ? "ダイビングナイフ" : "수중칼";
            case 150002:
                return language == ELanguage.English ? "Harpoon" : language == ELanguage.Chinese ? "鱼叉" : language == ELanguage.Japanese ? "銛" : "작살";
            case 150003:
                return language == ELanguage.English ? "Harpoon gun" : language == ELanguage.Chinese ? "鱼叉枪" : language == ELanguage.Japanese ? "ハープーンガン" : "작살총";
            case 150004:
                return language == ELanguage.English ? "Underwater gun" : language == ELanguage.Chinese ? "水下枪" : language == ELanguage.Japanese ? "水中銃" : "수중총";
            case 160000:
                return language == ELanguage.English ? "Raw rice" : language == ELanguage.Chinese ? "生米" : language == ELanguage.Japanese ? "生米" : "생쌀";
            case 170001:
                return language == ELanguage.English ? "Cashier" : language == ELanguage.Chinese ? "收银员" : language == ELanguage.Japanese ? "会計係" : "판매직원";
            case 170002:
                return language == ELanguage.English ? "Fish carrier" : language == ELanguage.Chinese ? "运鱼员" : language == ELanguage.Japanese ? "魚の運搬係" : "생선운반직원";
            case 170003:
                return language == ELanguage.English ? "Rice carrier" : language == ELanguage.Chinese ? "运米员" : language == ELanguage.Japanese ? "生米の運搬係" : "쌀운반직원";
            case 170004:
                return language == ELanguage.English ? "Sushi sashimi carrier" : language == ELanguage.Chinese ? "寿司鱼片运送员" : language == ELanguage.Japanese ? "寿司用刺身の運搬係" : "초밥회운반직원";
            case 170005:
                return language == ELanguage.English ? "Cooked-rice carrier" : language == ELanguage.Chinese ? "米饭运送员" : language == ELanguage.Japanese ? "ご飯の運搬係" : "밥운반직원";
            case 170006:
                return language == ELanguage.English ? "Sashimi carrier" : language == ELanguage.Chinese ? "刺身运送员" : language == ELanguage.Japanese ? "刺身の運搬係" : "회운반직원";
            case 170007:
                return language == ELanguage.English ? "Sushi carrier" : language == ELanguage.Chinese ? "寿司运送员" : language == ELanguage.Japanese ? "寿司の運搬係" : "초밥운반직원";
            case 180001:
                return language == ELanguage.English ? "Skin 1" : language == ELanguage.Chinese ? "外观 1" : language == ELanguage.Japanese ? "スキン 1" : "스킨1";
            case 180002:
                return language == ELanguage.English ? "Skin 2" : language == ELanguage.Chinese ? "外观 2" : language == ELanguage.Japanese ? "スキン 2" : "스킨2";
            case 180003:
                return language == ELanguage.English ? "Skin 3" : language == ELanguage.Chinese ? "外观 3" : language == ELanguage.Japanese ? "スキン 3" : "스킨3";
            case 180004:
                return language == ELanguage.English ? "Skin 4" : language == ELanguage.Chinese ? "外观 4" : language == ELanguage.Japanese ? "スキン 4" : "스킨4";
            case 180005:
                return language == ELanguage.English ? "Skin 5" : language == ELanguage.Chinese ? "外观 5" : language == ELanguage.Japanese ? "スキン 5" : "스킨5";
            case 180006:
                return language == ELanguage.English ? "Skin 6" : language == ELanguage.Chinese ? "外观 6" : language == ELanguage.Japanese ? "スキン 6" : "스킨6";
            case 180007:
                return language == ELanguage.English ? "Skin 7" : language == ELanguage.Chinese ? "外观 7" : language == ELanguage.Japanese ? "スキン 7" : "스킨7";
            case 180008:
                return language == ELanguage.English ? "Skin 8" : language == ELanguage.Chinese ? "外观 8" : language == ELanguage.Japanese ? "スキン 8" : "스킨8";
            case 180009:
                return language == ELanguage.English ? "Skin 9" : language == ELanguage.Chinese ? "外观 9" : language == ELanguage.Japanese ? "スキン 9" : "스킨9";
            case 180010:
                return language == ELanguage.English ? "Skin 10" : language == ELanguage.Chinese ? "外观 10" : language == ELanguage.Japanese ? "スキン 10" : "스킨10";
            case 201000:
                return language == ELanguage.English ? "Mullet cutting board" : language == ELanguage.Chinese ? "鲻鱼砧板" : language == ELanguage.Japanese ? "ボラのまな板" : "숭어 도마";
            case 201001:
                return language == ELanguage.English ? "Shrimp cutting board" : language == ELanguage.Chinese ? "虾砧板" : language == ELanguage.Japanese ? "エビのまな板" : "새우 도마";
            case 201002:
                return language == ELanguage.English ? "Pufferfish cutting board" : language == ELanguage.Chinese ? "河豚砧板" : language == ELanguage.Japanese ? "フグのまな板" : "복어 도마";
            case 201003:
                return language == ELanguage.English ? "Mackerel cutting board" : language == ELanguage.Chinese ? "鲭鱼砧板" : language == ELanguage.Japanese ? "サバのまな板" : "고등어 도마";
            case 201004:
                return language == ELanguage.English ? "Salmon cutting board" : language == ELanguage.Chinese ? "鲑鱼砧板" : language == ELanguage.Japanese ? "サーモンのまな板" : "연어 도마";
            case 201005:
                return language == ELanguage.English ? "Anglerfish cutting board" : language == ELanguage.Chinese ? "鮟鱇鱼砧板" : language == ELanguage.Japanese ? "チョウチンアンコウのまな板" : "초롱아귀 도마";
            case 201006:
                return language == ELanguage.English ? "Viperfish cutting board" : language == ELanguage.Chinese ? "蝰鱼砧板" : language == ELanguage.Japanese ? "ホウライエソのまな板" : "독사고기 도마";
            case 201007:
                return language == ELanguage.English ? "Olive flounder cutting board" : language == ELanguage.Chinese ? "牙鲆砧板" : language == ELanguage.Japanese ? "ヒラメのまな板" : "광어 도마";
            case 202000:
                return language == ELanguage.English ? "Mullet preparation station" : language == ELanguage.Chinese ? "鲻鱼料理台" : language == ELanguage.Japanese ? "ボラの調理台" : "숭어회 조리대";
            case 202001:
                return language == ELanguage.English ? "Shrimp preparation station" : language == ELanguage.Chinese ? "虾料理台" : language == ELanguage.Japanese ? "エビの調理台" : "새우회 조리대";
            case 202002:
                return language == ELanguage.English ? "Pufferfish preparation station" : language == ELanguage.Chinese ? "河豚料理台" : language == ELanguage.Japanese ? "フグの調理台" : "복어회 조리대";
            case 202003:
                return language == ELanguage.English ? "Mackerel preparation station" : language == ELanguage.Chinese ? "鲭鱼料理台" : language == ELanguage.Japanese ? "サバの調理台" : "고등어회 조리대";
            case 202004:
                return language == ELanguage.English ? "Salmon preparation station" : language == ELanguage.Chinese ? "鲑鱼料理台" : language == ELanguage.Japanese ? "サーモンの調理台" : "연어회 조리대";
            case 202005:
                return language == ELanguage.English ? "Anglerfish preparation station" : language == ELanguage.Chinese ? "鮟鱇鱼料理台" : language == ELanguage.Japanese ? "チョウチンアンコウの調理台" : "초롱아귀회 조리대";
            case 202006:
                return language == ELanguage.English ? "Viperfish preparation station" : language == ELanguage.Chinese ? "蝰鱼料理台" : language == ELanguage.Japanese ? "ホウライエソの調理台" : "독사고기회 조리대";
            case 202007:
                return language == ELanguage.English ? "Olive flounder preparation station" : language == ELanguage.Chinese ? "牙鲆料理台" : language == ELanguage.Japanese ? "ヒラメの調理台" : "광어회 조리대";
            case 203000:
                return language == ELanguage.English ? "Mullet sashimi display" : language == ELanguage.Chinese ? "鲻鱼刺身展示台" : language == ELanguage.Japanese ? "ボラの刺身売り場" : "숭어 사시미 매대";
            case 203001:
                return language == ELanguage.English ? "Shrimp sashimi display" : language == ELanguage.Chinese ? "虾刺身展示台" : language == ELanguage.Japanese ? "エビの刺身売り場" : "새우 사시미 매대";
            case 203002:
                return language == ELanguage.English ? "Pufferfish sashimi display" : language == ELanguage.Chinese ? "河豚刺身展示台" : language == ELanguage.Japanese ? "フグの刺身売り場" : "복어 사시미 매대";
            case 203003:
                return language == ELanguage.English ? "Mackerel sashimi display" : language == ELanguage.Chinese ? "鲭鱼刺身展示台" : language == ELanguage.Japanese ? "サバの刺身売り場" : "고등어 사시미 매대";
            case 203004:
                return language == ELanguage.English ? "Salmon sashimi display" : language == ELanguage.Chinese ? "鲑鱼刺身展示台" : language == ELanguage.Japanese ? "サーモンの刺身売り場" : "연어 사시미 매대";
            case 203005:
                return language == ELanguage.English ? "Anglerfish sashimi display" : language == ELanguage.Chinese ? "鮟鱇鱼刺身展示台" : language == ELanguage.Japanese ? "チョウチンアンコウの刺身売り場" : "초롱아귀 사시미 매대";
            case 203006:
                return language == ELanguage.English ? "Viperfish sashimi display" : language == ELanguage.Chinese ? "蝰鱼刺身展示台" : language == ELanguage.Japanese ? "ホウライエソの刺身売り場" : "독사고기 사시미 매대";
            case 203007:
                return language == ELanguage.English ? "Olive flounder sashimi display" : language == ELanguage.Chinese ? "牙鲆刺身展示台" : language == ELanguage.Japanese ? "ヒラメの刺身売り場" : "광어 사시미 매대";
            case 204000:
                return language == ELanguage.English ? "Mullet sushi display" : language == ELanguage.Chinese ? "鲻鱼寿司展示台" : language == ELanguage.Japanese ? "ボラの寿司売り場" : "숭어 초밥 매대";
            case 204001:
                return language == ELanguage.English ? "Shrimp sushi display" : language == ELanguage.Chinese ? "虾寿司展示台" : language == ELanguage.Japanese ? "エビの寿司売り場" : "새우 초밥 매대";
            case 204002:
                return language == ELanguage.English ? "Pufferfish sushi display" : language == ELanguage.Chinese ? "河豚寿司展示台" : language == ELanguage.Japanese ? "フグの寿司売り場" : "복어 초밥 매대";
            case 204003:
                return language == ELanguage.English ? "Mackerel sushi display" : language == ELanguage.Chinese ? "鲭鱼寿司展示台" : language == ELanguage.Japanese ? "サバの寿司売り場" : "고등어 초밥 매대";
            case 204004:
                return language == ELanguage.English ? "Salmon sushi display" : language == ELanguage.Chinese ? "鲑鱼寿司展示台" : language == ELanguage.Japanese ? "サーモンの寿司売り場" : "연어 초밥 매대";
            case 204005:
                return language == ELanguage.English ? "Anglerfish sushi display" : language == ELanguage.Chinese ? "鮟鱇鱼寿司展示台" : language == ELanguage.Japanese ? "チョウチンアンコウの寿司売り場" : "초롱아귀 초밥 매대";
            case 204006:
                return language == ELanguage.English ? "Viperfish sushi display" : language == ELanguage.Chinese ? "蝰鱼寿司展示台" : language == ELanguage.Japanese ? "ホウライエソの寿司売り場" : "독사고기 초밥 매대";
            case 204007:
                return language == ELanguage.English ? "Olive flounder sushi display" : language == ELanguage.Chinese ? "牙鲆寿司展示台" : language == ELanguage.Japanese ? "ヒラメの寿司売り場" : "광어 초밥 매대";
            case 205000:
                return language == ELanguage.English ? "Rice cooker" : language == ELanguage.Chinese ? "电饭煲" : language == ELanguage.Japanese ? "炊飯器" : "밥솥";
            case 206000:
                return language == ELanguage.English ? "Sales counter" : language == ELanguage.Chinese ? "销售台" : language == ELanguage.Japanese ? "販売台" : "판매대";
            case 207000:
                return language == ELanguage.English ? "Storage" : language == ELanguage.Chinese ? "仓库" : language == ELanguage.Japanese ? "倉庫" : "창고";
            default:
                return null;
        }
    }

    public static int FindID( string value )
    {
        switch( value )
        {
            case "30 FPS": return 24;
            case "60 FPS": return 25;
            case "AssembleStand": return 500;
            case "Attack": return 64;
            case "Button": return 501;
            case "Buy": return 45;
            case "DGScene": return 502;
            case "Emplyoee": return 40;
            case "English": return 15;
            case "Equipment": return 39;
            case "Gold : 00": return 503;
            case "Google": return 12;
            case "Google 계정 인증 중...": return 84;
            case "Lv. {0} → <color=#087BFF>Lv. {1}</color>": return 203;
            case "Lv.{0}": return 201;
            case "New Text": return 504;
            case "Normal Depth": return 505;
            case "O2": return 65;
            case "O<sub>2</sub>": return 65;
            case "Return": return 63;
            case "RiceMakeStand": return 506;
            case "SaShimiStand": return 507;
            case "Stand": return 72;
            case "Total Count :": return 211;
            case "Total Weight :": return 62;
            case "X": return 5;
            case "{0:0.0} / {1:0.0} kg": return 205;
            case "{0:0.0}/{1:0.0} kg": return 208;
            case "{0:0} m": return 207;
            case "{0:0}%": return 209;
            case "{0:0}/{1:0}": return 206;
            case "{0}\n{1} / {2}": return 9;
            case "{0} : {1:0} / {2}": return 200;
            case "{0} 만들기": return 78;
            case "{0} 잡고 귀환": return 77;
            case "{0} 해금": return 73;
            case "{0} 획득": return 79;
            case "{0}%\n{1}": return 93;
            case "{0}/{1}": return 210;
            case "{0}마리": return 204;
            case "中文": return 16;
            case "日本語": return 17;
            case "강화": return 53;
            case "강화는 강화 가능한 아이템에만 표시됩니다.": return 59;
            case "강화석": return 44;
            case "강화하기": return 54;
            case "강화하면 아이템의 효과가 상승합니다.": return 58;
            case "개인정보 처리방침": return 27;
            case "게스트 로그인": return 11;
            case "게스트 로그인 중...": return 85;
            case "게임 버전": return 29;
            case "게임 설정 데이터 불러오는 중...": return 92;
            case "게임 설정을 불러오지 못했습니다. 다시 실행해 주세요.": return 90;
            case "게임 씬 이동에 실패했습니다.": return 97;
            case "게임 씬을 찾을 수 없습니다. 다시 실행해 주세요.": return 95;
            case "계정": return 20;
            case "계정 ID": return 31;
            case "계정 ID 없음": return 37;
            case "고객 문의": return 28;
            case "고객 지원": return 19;
            case "고등어": return 110003;
            case "고등어 도마": return 201003;
            case "고등어 사시미 매대": return 203003;
            case "고등어 초밥 매대": return 204003;
            case "고등어초밥": return 130003;
            case "고등어회": return 120003;
            case "고등어회 조리대": return 202003;
            case "골드": return 42;
            case "골드 획득": return 74;
            case "공격": return 64;
            case "광어": return 110007;
            case "광어 도마": return 201007;
            case "광어 사시미 매대": return 203007;
            case "광어 잡기": return 1003;
            case "광어 초밥 매대": return 204007;
            case "광어초밥": return 130007;
            case "광어초밥 만들기": return 1006;
            case "광어회": return 120007;
            case "광어회 조리대": return 202007;
            case "구글 로그인은 Android 또는 iOS 기기에서 테스트해주세요.": return 83;
            case "구매하기": return 45;
            case "그래픽": return 18;
            case "닉네임": return 30;
            case "닉네임 없음": return 36;
            case "다이아": return 43;
            case "다이아 획득": return 75;
            case "닫기": return 5;
            case "데이터 로드 완료": return 96;
            case "데이터 로딩 실행 중 오류가 발생했습니다.": return 88;
            case "독사고기": return 110006;
            case "독사고기 도마": return 201006;
            case "독사고기 사시미 매대": return 203006;
            case "독사고기 초밥 매대": return 204006;
            case "독사고기초밥": return 130006;
            case "독사고기회": return 120006;
            case "독사고기회 조리대": return 202006;
            case "로그인에 실패했습니다. 다시 시도해주세요.": return 87;
            case "로그인을 실행할 수 없습니다. 다시 시도해 주세요.": return 86;
            case "맨손": return 150000;
            case "메인 퀘스트 완료": return 8;
            case "바다": return 3;
            case "바다 입장": return 70;
            case "밥솥": return 205000;
            case "밥운반직원": return 170005;
            case "배경음": return 21;
            case "백엔드 초기화 중...": return 80;
            case "보유 {0:N0}개": return 202;
            case "복사": return 32;
            case "복어": return 110002;
            case "복어 도마": return 201002;
            case "복어 사시미 매대": return 203002;
            case "복어 초밥 매대": return 204002;
            case "복어초밥": return 130002;
            case "복어회": return 120002;
            case "복어회 조리대": return 202002;
            case "상점": return 1;
            case "새우": return 110001;
            case "새우 도마": return 201001;
            case "새우 사시미 매대": return 203001;
            case "새우 잡기": return 1002;
            case "새우 초밥 매대": return 204001;
            case "새우초밥": return 130001;
            case "새우초밥 만들기": return 1005;
            case "새우회": return 120001;
            case "새우회 조리대": return 202001;
            case "생선운반직원": return 170002;
            case "생쌀": return 160000;
            case "서버 초기화에 실패했습니다. 게임을 다시 실행해주세요.": return 81;
            case "설정": return 4;
            case "수중총": return 150004;
            case "수중칼": return 150001;
            case "숭어": return 110000;
            case "숭어 도마": return 201000;
            case "숭어 사시미 매대": return 203000;
            case "숭어 잡기": return 1001;
            case "숭어 초밥 매대": return 204000;
            case "숭어초밥": return 130000;
            case "숭어초밥 만들기": return 1004;
            case "숭어회": return 120000;
            case "숭어회 조리대": return 202000;
            case "스킨": return 41;
            case "스킨1": return 180001;
            case "스킨10": return 180010;
            case "스킨2": return 180002;
            case "스킨3": return 180003;
            case "스킨4": return 180004;
            case "스킨5": return 180005;
            case "스킨6": return 180006;
            case "스킨7": return 180007;
            case "스킨8": return 180008;
            case "스킨9": return 180009;
            case "시설 해금": return 72;
            case "쌀운반직원": return 170003;
            case "아이템 설명": return 50;
            case "아이템 이름": return 49;
            case "아이템 정보": return 46;
            case "아이템 종류": return 47;
            case "아직 초기화 중입니다...": return 82;
            case "언어": return 13;
            case "연어": return 110004;
            case "연어 도마": return 201004;
            case "연어 사시미 매대": return 203004;
            case "연어 초밥 매대": return 204004;
            case "연어초밥": return 130004;
            case "연어회": return 120004;
            case "연어회 조리대": return 202004;
            case "열기": return 33;
            case "원희의 바다": return 10;
            case "음 켜기": return 35;
            case "음소거": return 34;
            case "이동할 게임 씬이 설정되지 않았습니다.": return 94;
            case "이용약관": return 26;
            case "작살": return 150002;
            case "작살총": return 150003;
            case "잠수 결과": return 60;
            case "잡은 물고기": return 61;
            case "장비": return 39;
            case "장착 중": return 48;
            case "장착 해제": return 56;
            case "장착하기": return 55;
            case "재료": return 38;
            case "전체 초밥 만들기": return 1007;
            case "지은밥": return 140000;
            case "직원": return 40;
            case "창고": return 207000;
            case "초롱아귀": return 110005;
            case "초롱아귀 도마": return 201005;
            case "초롱아귀 사시미 매대": return 203005;
            case "초롱아귀 초밥 매대": return 204005;
            case "초롱아귀초밥": return 130005;
            case "초롱아귀회": return 120005;
            case "초롱아귀회 조리대": return 202005;
            case "초밥운반직원": return 170007;
            case "초밥회운반직원": return 170004;
            case "총 무게": return 62;
            case "총 수량": return 211;
            case "취소": return 7;
            case "타운": return 2;
            case "타운 입장": return 71;
            case "타운으로 돌아가기": return 63;
            case "판매대": return 206000;
            case "판매직원": return 170001;
            case "평판 획득": return 76;
            case "프레임 제한": return 23;
            case "플레이어 데이터 불러오는 중 ({0}/{1})": return 91;
            case "플레이어 데이터를 불러오지 못했습니다.\n게임을 다시 실행해 주세요.": return 89;
            case "필요 재료": return 57;
            case "한국어": return 14;
            case "확인": return 6;
            case "회운반직원": return 170006;
            case "효과 / 능력치": return 51;
            case "효과 항목": return 52;
            case "효과음": return 22;
            default: return 0;
        }
    }
}
