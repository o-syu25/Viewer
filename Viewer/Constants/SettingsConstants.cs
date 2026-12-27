/// <summary>
/// - SettingsConstants.cs
/// - 設定画面・設定の保存に関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// 設定画面・設定の保存に関する定数
    /// </summary>
    public static class SettingsConstants
    {
        /// <summary>
        /// 設定ウィンドウのタイトル
        /// </summary>
        public const string SettingsWindowTitle = "設定";

        /// <summary>
        /// 設定ウィンドウの幅 (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int SettingsWindowWidth = 960;

        /// <summary>
        /// 設定ウィンドウの高さ (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int SettingsWindowHeight = 720;

        /// <summary>
        /// 起動時に開く JPG フォルダーを保存する、アプリの設定のキー
        /// </summary>
        public const string JpgFolderSettingKey = "DefaultJpgFolder";

        /// <summary>
        /// 比較・リネームで初期値にする RAW フォルダーを保存する、アプリの設定のキー
        /// </summary>
        public const string RawFolderSettingKey = "DefaultRawFolder";

        /// <summary>
        /// 振り分けで初期値にするフォルダーを保存する、アプリの設定のキー
        /// </summary>
        public const string DistributeFolderSettingKey = "DefaultDistributeFolder";

        /// <summary>
        /// ファイル名の一括変更の「検索する文字列」の既定値を保存する、アプリの設定のキー
        /// </summary>
        public const string RenameFindTextSettingKey = "DefaultRenameFindText";

        /// <summary>
        /// ファイル名の一括変更の「任意の文字列」の既定値を保存する、アプリの設定のキー
        /// </summary>
        public const string RenamePrefixSettingKey = "DefaultRenamePrefix";

        /// <summary>
        /// ファイル名の一括変更の「桁数」(連番) の既定値を保存する、アプリの設定のキー
        /// </summary>
        public const string RenameDigitsSettingKey = "DefaultRenameDigits";

        /// <summary>
        /// ファイル名一覧の表示/非表示を保存する、アプリの設定のキー
        /// </summary>
        public const string FileListVisibleSettingKey = "IsFileListVisible";

        /// <summary>
        /// メタデータの表示/非表示を保存する、アプリの設定のキー
        /// </summary>
        public const string MetadataVisibleSettingKey = "IsMetadataVisible";

        /// <summary>
        /// ファイル名一覧の並び順を保存する、アプリの設定のキー
        /// </summary>
        public const string SortModeSettingKey = "FileSortMode";

        /// <summary>
        /// 最近開いたフォルダーを保存する、アプリの設定のキー
        /// </summary>
        public const string RecentFoldersSettingKey = "RecentFolders";

        /// <summary>
        /// 最近開いたフォルダーを保存するときの区切り文字 (パスに使えない文字にする)
        /// </summary>
        public const char RecentFolderSeparator = '|';

        /// <summary>
        /// 最近開いたフォルダーとして残す件数
        /// </summary>
        public const int MaxRecentFolders = 5;

        /// <summary>
        /// サブウィンドウの大きさを保存する、アプリの設定のキー ({0}: ウィンドウの名前)
        /// </summary>
        public const string WindowSizeSettingKeyFormat = "WindowSize_{0}";

        /// <summary>
        /// サブウィンドウの大きさを保存するときの、幅と高さの区切り文字 (例: "900,640")
        /// </summary>
        public const char WindowSizeSeparator = ',';

        /// <summary>
        /// 保存したサブウィンドウの大きさとして使う、幅・高さの最小値 (これより小さい値は使わず、既定の大きさにする)
        /// </summary>
        public const int MinSavedWindowSize = 200;

        /// <summary>
        /// 大きさを保存するときの、リネームウィンドウの名前
        /// </summary>
        public const string RenameWindowName = "Rename";

        /// <summary>
        /// 大きさを保存するときの、フォルダー比較ウィンドウの名前
        /// </summary>
        public const string CompareWindowName = "Compare";

        /// <summary>
        /// 大きさを保存するときの、振り分けウィンドウの名前
        /// </summary>
        public const string DistributeWindowName = "Distribute";

        /// <summary>
        /// 大きさを保存するときの、設定ウィンドウの名前
        /// </summary>
        public const string SettingsWindowName = "Settings";

        /// <summary>
        /// 設定ファイル (JSON) の拡張子
        /// </summary>
        public const string SettingsFileExtension = ".json";

        /// <summary>
        /// 保存・読み込みダイアログに表示する、設定ファイルの種類の名前
        /// </summary>
        public const string SettingsFileTypeLabel = "JSON ファイル";

        /// <summary>
        /// 書き出しの保存ダイアログの初期のファイル名
        /// </summary>
        public const string SettingsFileSuggestedName = "Viewer_settings";

        /// <summary>
        /// 設定を書き出したときのメッセージ ({0}: 保存したファイルのパス)
        /// </summary>
        public const string SettingsExportedFormat = "設定を書き出しました。\n{0}";

        /// <summary>
        /// 設定を書き出せなかったときのメッセージ
        /// </summary>
        public const string SettingsExportFailedText =
            "設定を書き出せませんでした。ファイルが使用中でないか、保存先に書き込めるか確認してください。";

        /// <summary>
        /// 設定を読み込んだときのメッセージ ({0}: 読み込んだファイルのパス)
        /// </summary>
        public const string SettingsImportedFormat = "設定を読み込みました。\n{0}";

        /// <summary>
        /// 設定を読み込めなかったときのメッセージ
        /// </summary>
        public const string SettingsImportFailedText =
            "設定を読み込めませんでした。このアプリで書き出した JSON ファイルか確認してください。";

        /// <summary>
        /// 既定のフォルダーを作る、ピクチャーフォルダーの中のフォルダー名
        /// </summary>
        public const string AppFolderName = "Viewer";

        /// <summary>
        /// 既定の JPG フォルダーの名前 (ピクチャー\Viewer の中)
        /// </summary>
        public const string DefaultJpgSubFolderName = "JPG";

        /// <summary>
        /// 既定の RAW フォルダーの名前 (ピクチャー\Viewer の中)
        /// </summary>
        public const string DefaultRawSubFolderName = "RAW";

        /// <summary>
        /// ピクチャーフォルダーを取得できなかったときに使う、ユーザーのフォルダーの中のフォルダー名
        /// </summary>
        public const string FallbackPicturesFolderName = "Pictures";
    }
}
