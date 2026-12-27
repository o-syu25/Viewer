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
        public const int SettingsWindowWidth = 800;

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
