/// <summary>
/// - AppInfoConstants.cs
/// - ヘルプのバージョン情報に関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// ヘルプのバージョン情報に関する定数
    /// </summary>
    public static class AppInfoConstants
    {
        /// <summary>
        /// バージョン情報のダイアログタイトル
        /// </summary>
        public const string VersionInfoTitle = "バージョン情報";

        /// <summary>
        /// バージョン情報に表示するアプリ名
        /// </summary>
        public const string AppName = "Viewer";

        /// <summary>
        /// バージョン情報に表示する文言 ({0}: アプリ名、{1}: バージョン)
        /// </summary>
        public const string VersionInfoFormat = "{0}\nバージョン {1}";

        /// <summary>
        /// バージョン番号の書式 ({0}: Major、{1}: Minor、{2}: Build、{3}: Revision)
        /// </summary>
        public const string VersionNumberFormat = "{0}.{1}.{2}.{3}";

        /// <summary>
        /// バージョンを取得できなかったときに、バージョンの代わりに表示する文言
        /// </summary>
        public const string UnknownVersionText = "不明 (取得できませんでした)";
    }
}
