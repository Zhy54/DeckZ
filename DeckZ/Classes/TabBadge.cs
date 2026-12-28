using System;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

namespace DeckZ.Classes;

// Only built-in identifiers and the file names produced by KeepIcon are saved.
// Never follow external paths supplied by an imported tab definition.
public sealed record TabBadge
{
    [JsonPropertyName("art")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Art { get; init; }

    [JsonPropertyName("hidden")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Hidden { get; init; }

    [JsonPropertyName("tint")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Tint { get; init; }

    internal sealed record Choice(string Id, string Glyph, string Emoji, string Zh, string En, string Ja, string Ko, string Tags)
    {
        internal string Title(string language) => language switch
        {
            "zh-CN" => Zh, "ja-JP" => Ja, "ko-KR" => Ko, _ => En
        };
        private readonly string index = string.Join(" ", Id, Emoji, Zh, En, Ja, Ko, Tags);
        internal bool Matches(string term) => index.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    // Stable names keep existing tab definitions portable across UI languages.
    internal static readonly Choice[] Catalog =
    {
        new("Folder", "\uE8B7", "📁", "文件夹", "Folder", "フォルダー", "폴더", "files 文件 目录"),
        new("Home", "\uE80F", "🏠", "主页", "Home", "ホーム", "홈", "首页 房子 house"),
        new("Book", "\uE8F1", "📚", "书籍", "Books", "本", "책", "阅读 资料 文献 图书馆 library reading"),
        new("Study", "\uE7BE", "🎓", "学习", "Study", "学習", "학습", "教育 课程 学校 education school university"),
        new("Edit", "\uE70F", "✏️", "写作", "Writing", "執筆", "글쓰기", "笔 编辑 小说 write pen pencil"),
        new("Code", "\uE943", "💻", "代码", "Code", "コード", "코드", "开发 编程 程序 Codex IDE development"),
        new("Terminal", "\uE756", "🖱️", "终端", "Terminal", "ターミナル", "터미널", "命令行 shell cmd powershell console"),
        new("Work", "\uE821", "💼", "工作", "Work", "仕事", "업무", "办公 公文包 office business"),
        new("Music", "\uE8D6", "🎵", "音乐", "Music", "音楽", "음악", "歌曲 音符 audio song"),
        new("Movies", "\uE8B2", "🍿", "电影", "Movies", "映画", "영화", "视频 影视 films video"),
        new("Games", "\uE7FC", "🎮", "游戏", "Games", "ゲーム", "게임", "玩 手柄 gaming gamepad"),
        new("Palette", "\uE790", "🎨", "绘图", "Art", "描画", "그림", "配色 调色板 绘画 设计 design paint"),
        new("Health", "\uE9D9", "🩺", "医疗", "Health", "医療", "의료", "医学 医院 心率 medicine hospital"),
        new("Tools", "\uE90F", "🔧", "工具", "Tools", "ツール", "도구", "扳手 修理 实用 utilities wrench"),
        new("Nature", "\uEC0A", "🌿", "自然", "Nature", "自然", "자연", "植物 叶子 环境 leaf ecology"),
        new("Shopping", "\uE7BF", "🛒", "购物", "Shopping", "買い物", "쇼핑", "商店 超市 cart store"),
        new("Chart", "\uE904", "📊", "图表", "Charts", "グラフ", "차트", "统计 数据 分析 finance data statistics"),
        new("Wallet", "\uE8C7", "💰", "财务", "Finance", "会計", "금융", "金钱 支付 银行 账单 钱包 money payment card"),
        new("Table", "\uE80A", "🗓️", "表格", "Spreadsheet", "表", "표", "网格 数字 Excel tables grid"),
        new("Calculator", "\uE8EF", "🧮", "计算器", "Calculator", "電卓", "계산기", "数学 math"),
        new("Checklist", "\uE762", "✅", "待办", "Tasks", "タスク", "할일", "清单 计划 任务 todo checklist ticktick"),
        new("Globe", "\uE774", "🌐", "浏览器", "Browser", "ブラウザー", "브라우저", "网络 上网 网页 网站 地球 web internet globe world"),
        new("Train", "\uE7C0", "🚆", "旅行", "Travel", "旅行", "여행", "火车 交通 train trip"),
        new("Cloud", "\uE753", "☁️", "云盘", "Cloud", "クラウド", "클라우드", "备份 同步 drive storage"),
        new("Settings", "\uE713", "⚙️", "设置", "Settings", "設定", "설정", "齿轮 系统 gear config"),
        new("People", "\uE716", "👥", "联系人", "People", "連絡先", "연락처", "好友 组织 团队 联系 通讯录 team contacts"),
        new("Labs", "\uE950", "🧪", "科技", "Technology", "テクノロジー", "기술", "实验 科研 研究 AI chip science research CPU"),
        new("Idea", "\uEA80", "💡", "灵感", "Ideas", "アイデア", "아이디어", "灯泡 创意 light bulb"),
        new("Heart", "\uEB51", "❤️", "喜爱", "Heart", "ハート", "하트", "收藏 爱心 love"),
        new("Star", "\uE735", "⭐", "收藏", "Favorites", "お気に入り", "즐겨찾기", "常用 重点 星标 星星 star bookmarks"),
        new("Chat", "\uE8F2", "💬", "聊天", "Chat", "チャット", "채팅", "消息 社交 微信 QQ Slack messenger social"),
        new("Mail", "\uE715", "📧", "邮件", "Mail", "メール", "메일", "信封 通讯 email outlook"),
        new("Document", "\uE8A5", "📄", "文档", "Document", "文書", "문서", "文件 文章 纸张 file word PDF paper"),
        new("Clipboard", "\uE8C8", "📋", "复制", "Copy", "コピー", "복사", "剪贴板 粘贴 paste clipboard"),
        new("Archive", "\uE7B8", "📦", "归档", "Archive", "アーカイブ", "보관", "存档 盒子 箱子 压缩 box package zip"),
        new("Download", "\uE78C", "📥", "下载", "Download", "ダウンロード", "다운로드", "保存 磁盘 导入 save import"),
        new("Picture", "\uE91B", "🖼️", "图片", "Photos", "写真", "사진", "照片 图像 相册 截图 image gallery"),
        new("Camera", "\uE722", "📷", "相机", "Camera", "カメラ", "카메라", "摄影 照相 拍照 photo"),
        new("Video", "\uE786", "🎬", "视频", "Video", "動画", "비디오", "播放 影视 剪辑 play media"),
        new("Headphones", "\uE7F6", "🎧", "耳机", "Headphones", "ヘッドホン", "헤드폰", "音乐 听歌 audio podcast"),
        new("Microphone", "\uE720", "🎤", "录音", "Recording", "録音", "녹음", "话筒 麦克风 声音 mic voice"),
        new("Volume", "\uE767", "🔊", "声音", "Volume", "音量", "음량", "音频 音量 扬声器 audio speaker"),
        new("Print", "\uE8B6", "🖨️", "打印", "Print", "印刷", "인쇄", "打印机 printer"),
        new("Language", "\uE8C1", "🌏", "翻译", "Translation", "翻訳", "번역", "本地化 语言 文字 language dictionary l10n"),
        new("Font", "\uE8D2", "🔤", "字体", "Fonts", "フォント", "글꼴", "字号 排版 文字 名称 text type"),
        new("Clock", "\uE823", "🕓", "时钟", "Clock", "時計", "시계", "时间 计时 time"),
        new("Calendar", "\uE787", "📅", "日历", "Calendar", "カレンダー", "달력", "日期 安排 日程 工作计划 date schedule"),
        new("Reminder", "\uE781", "🔔", "提醒", "Alerts", "通知", "알림", "消息 通知 闹钟 bell alarm"),
        new("Monitor", "\uE7F4", "🖥️", "桌面", "Desktop", "デスクトップ", "데스크톱", "电脑 屏幕 显示器 PC computer display"),
        new("Laptop", "\uE770", "🧑‍💻", "电脑", "Laptop", "パソコン", "노트북", "笔记本 开发 computer"),
        new("Phone", "\uE8EA", "📱", "手机", "Phone", "スマホ", "스마트폰", "电话 设备 mobile"),
        new("Keyboard", "\uE772", "⌨️", "键盘", "Keyboard", "キーボード", "키보드", "输入 快捷键 input hotkey"),
        new("Apps", "\uE8A9", "🧩", "应用", "Apps", "アプリ", "앱", "软件 网格 程序 工具 launcher applications"),
        new("System", "\uE7E8", "🔌", "电源", "Power", "電源", "전원", "关机 系统 shutdown"),
        new("Wifi", "\uE701", "📶", "无线", "Wi-Fi", "無線", "무선", "网络 连接 wifi network"),
        new("Security", "\uE7EF", "🛡️", "安全", "Security", "セキュリティ", "보안", "盾牌 防护 隐私 shield privacy"),
        new("Key", "\uE8D7", "🔑", "钥匙", "Key", "鍵", "열쇠", "密码 登录 password"),
        new("Lock", "\uE72E", "🔒", "私人", "Private", "非公開", "개인", "加锁 隐私 lock"),
        new("Pin", "\uE718", "📌", "固定", "Pin", "ピン", "고정", "图钉 置顶 快速"),
        new("Flag", "\uE7C1", "🚩", "旗帜", "Flag", "フラグ", "깃발", "标记 重要 目标 mark"),
        new("Location", "\uECAF", "📍", "位置", "Location", "場所", "위치", "地图 出行 导航 map"),
        new("Compass", "\uE7C6", "🧭", "导航", "Navigation", "ナビ", "탐색", "路线 指南针 travel"),
        new("Search", "\uE721", "🔍", "搜索", "Search", "検索", "검색", "查找 放大镜 find everything"),
        new("Sync", "\uE8EE", "🔄", "同步", "Sync", "同期", "동기화", "刷新 循环 更新 refresh"),
        new("Moon", "\uE708", "🌙", "夜间", "Night", "夜間", "야간", "月亮 深色 睡眠 moon dark"),
        new("Sun", "\uE706", "☀️", "白天", "Day", "昼間", "주간", "太阳 亮度 天气 sun brightness"),
        new("News", "\uE8A1", "📰", "新闻", "News", "ニュース", "뉴스", "资讯 阅读 报纸"),
        new("Radio", "\uE789", "📢", "公告", "Broadcast", "お知らせ", "공지", "扩音器 宣传 通知 announcement"),
        new("Save", "\uE74E", "💾", "保存", "Save", "保存", "저장", "磁盘 存档"),
        new("Crop", "\uE8C6", "✂️", "剪切", "Cut", "切り取り", "잘라내기", "剪刀 剪辑 截图 scissors"),
        new("Storage", "\uE7F1", "🗂️", "存储", "Storage", "ストレージ", "저장소", "内存卡 文件夹 memory drive disk"),
        new("Repair", "\uEC7A", "🧰", "维护", "Repair", "メンテナンス", "유지보수", "修复 工具箱 工具 toolbox"),
        new("Lab", null, "🔬", "显微镜", "Microscope", "顕微鏡", "현미경", "生物 实验 科研 医学 science lab"),
        new("DNA", null, "🧬", "基因", "Genetics", "遺伝子", "유전자", "生物 医学 基因组 DNA"),
        new("Brain", null, "🧠", "大脑", "Brain", "脳", "뇌", "思维 AI 学习 mind"),
        new("Robot", null, "🤖", "机器人", "Robot", "ロボット", "로봇", "智能 AI 大模型 chatbot Codex"),
        new("Cat", null, "🐱", "猫", "Cat", "猫", "고양이", "宠物 animal"),
        new("Dog", null, "🐾", "宠物", "Pets", "ペット", "반려동물", "狗 爪子 动物 dog paw"),
        new("Rocket", null, "🚀", "火箭", "Rocket", "ロケット", "로켓", "启动 发射 launch"),
        new("Plane", null, "✈️", "飞机", "Plane", "飛行機", "비행기", "旅行 出行 travel flight"),
        new("Coffee", null, "☕", "咖啡", "Coffee", "コーヒー", "커피", "喝茶 休息 break"),
        new("Food", null, "🍜", "美食", "Food", "食事", "음식", "吃饭 餐厅 dinner"),
        new("Sport", null, "🏋️", "运动", "Fitness", "運動", "운동", "健身 体育 举重 哑铃 gym sport"),
        new("Flower", null, "🌸", "花朵", "Flower", "花", "꽃", "樱花 植物"),
        new("Smile", null, "😀", "微笑", "Smile", "笑顔", "미소", "开心 表情 happy"),
        new("Fire", null, "🔥", "热门", "Fire", "炎", "불", "火焰 hot"),
        new("Spark", null, "✨", "闪光", "Sparkles", "きらめき", "반짝임", "星星 AI magic"),
        new("Bookshelf", null, "📖", "阅读", "Reading", "読書", "독서", "书 论文 读书 文献 books read"),
        new("Memo", null, "📝", "笔记", "Notes", "ノート", "메모", "日记 记录 写作 memo"),
        new("Basket", null, "🧺", "收纳", "Basket", "収納", "바구니", "篮子 收藏"),
        new("Scale", null, "⚖️", "天平", "Scales", "天秤", "저울", "法律 平衡 law"),
        new("Game", null, "🎲", "桌游", "Dice", "サイコロ", "주사위", "游戏 棋牌 游戏机 games"),
        new("Puzzle", null, "🧱", "积木", "Blocks", "ブロック", "블록", "拼装 建模 游戏"),
        new("Ocean", null, "🌊", "海洋", "Ocean", "海", "바다", "水 浪花 wave"),
        new("Mountain", null, "🏔️", "山峰", "Mountain", "山", "산", "风景 旅行 travel"),
        new("Car", null, "🚗", "汽车", "Car", "車", "자동차", "交通 旅行 travel"),
        new("Trophy", null, "🏆", "奖杯", "Trophy", "トロフィー", "트로피", "成就 荣誉 游戏"),
        new("Medicine", null, "💊", "药物", "Medicine", "薬", "약", "健康 医疗 医学"),
    };

    internal static readonly Choice[] Symbols = Catalog.Where(c => c.Glyph != null).ToArray();
    private static readonly System.Collections.Generic.Dictionary<string, Choice> lookup =
        Catalog.ToDictionary(c => c.Id, StringComparer.Ordinal);

    internal static bool IsEmoji(string key) => key?.StartsWith("Emoji.", StringComparison.Ordinal) == true;
    internal static string Glyph(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        bool emoji = IsEmoji(key);
        if (!lookup.TryGetValue(emoji ? key[6..] : key, out var item)) return null;
        return emoji ? item.Emoji : item.Glyph;
    }

    internal static Choice[] Find(string search, bool emoji)
    {
        var terms = (search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var source = emoji ? Catalog : Symbols;
        return terms.Length == 0 ? source : source.Where(item => terms.All(item.Matches)).ToArray();
    }

    internal static bool IsLocalArt(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length is < 68 or > 69 ||
            value[64] != '.' || !value.Take(64).All(Uri.IsHexDigit)) return false;
        return value[64..].ToLowerInvariant() is ".ico" or ".jpg" or ".jpeg" or ".bmp" or ".png" or ".gif";
    }

    internal static string FilePath(string settings, string value)
    {
        if (!IsLocalArt(value)) return null;
        string path = Path.Combine(settings, "Icons", value);
        return File.Exists(path) ? path : null;
    }

    internal TabBadge Normalize(bool special)
    {
        if (special) return Hidden ? new() { Hidden = true } : null;
        bool symbol = Glyph(Art) != null;
        if (!symbol && !IsLocalArt(Art)) return null;
        return symbol && !IsEmoji(Art) && Tint is >= 0 and <= 8 ? this : this with { Tint = 0 };
    }

    internal static int Space(bool color, bool badge) => (color ? 15 : 0) + (badge ? 21 : 0);
}
