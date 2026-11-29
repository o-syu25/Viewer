/// <summary>
/// - CompareConstants.cs
/// - フォルダー比較ウィンドウに関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// フォルダー比較ウィンドウに関する定数
    /// </summary>
    public static class CompareConstants
    {
        /// <summary>
        /// フォルダー比較ウィンドウのタイトル
        /// </summary>
        public const string CompareWindowTitle = "フォルダー比較";

        /// <summary>
        /// フォルダー比較ウィンドウの幅 (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int CompareWindowWidth = 900;

        /// <summary>
        /// フォルダー比較ウィンドウの高さ (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int CompareWindowHeight = 640;

        /// <summary>
        /// フォルダーが選択されていないときの案内
        /// </summary>
        public const string SelectFoldersText = "JPGフォルダーとARWフォルダーを選択してください。";

        /// <summary>
        /// JPG フォルダーに JPG が1件も無いときのメッセージ (すべての ARW が対象になってしまうため実行させない)
        /// </summary>
        public const string NoJpgFilesText =
            "JPGフォルダーにJPGファイルがありません。すべてのARWが移動対象になってしまうため、差分削除はできません。";

        /// <summary>
        /// 移動対象の ARW が無いときのメッセージ
        /// </summary>
        public const string NoDiffText = "差分のARWファイルはありません。";

        /// <summary>
        /// フォルダーの読み込みに失敗したときのメッセージ
        /// </summary>
        public const string CompareLoadFailedText =
            "フォルダーを読み込めませんでした。フォルダーが移動・削除されていないか確認してください。";

        /// <summary>
        /// 差分削除の確認ダイアログの実行ボタンの文言
        /// </summary>
        public const string MoveButtonLabel = "移動する";
    }
}
