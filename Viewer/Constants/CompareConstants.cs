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
        /// 残す側「JPG を残す」のインデックス (同名の JPG が無い RAW を移動する。既定)
        /// </summary>
        public const int KeepJpgIndex = 0;

        /// <summary>
        /// 残す側「RAW を残す」のインデックス (同名の RAW が無い JPG を移動する)
        /// </summary>
        public const int KeepRawIndex = 1;

        /// <summary>
        /// フォルダーが選択されていないときの案内
        /// </summary>
        public const string SelectFoldersText = "JPGフォルダーとRAWフォルダーを選択してください。";

        /// <summary>
        /// JPG フォルダーに JPG が1件も無いときのメッセージ (すべての RAW が対象になってしまうため実行させない)
        /// </summary>
        public const string NoJpgFilesText =
            "JPGフォルダーにJPGファイルがありません。すべてのRAWが移動対象になってしまうため、差分削除はできません。";

        /// <summary>
        /// RAW を残すときに、RAW フォルダーに RAW が1件も無いときのメッセージ (すべての JPG が対象になってしまうため実行させない)
        /// </summary>
        public const string NoRawFilesText =
            "RAWフォルダーにRAWファイルがありません。すべてのJPGが移動対象になってしまうため、差分削除はできません。";

        /// <summary>
        /// 移動対象の RAW が無いときのメッセージ (JPG を残すとき)
        /// </summary>
        public const string NoDiffText = "差分のRAWファイルはありません。";

        /// <summary>
        /// 移動対象の JPG が無いときのメッセージ (RAW を残すとき)
        /// </summary>
        public const string NoJpgDiffText = "差分のJPGファイルはありません。";

        /// <summary>
        /// 一覧の見出し (JPG を残すとき)
        /// </summary>
        public const string RawDiffHeaderText = "移動対象のRAWファイル";

        /// <summary>
        /// 一覧の見出し (RAW を残すとき)
        /// </summary>
        public const string JpgDiffHeaderText = "移動対象のJPGファイル";

        /// <summary>
        /// フォルダーの読み込みに失敗したときのメッセージ
        /// </summary>
        public const string CompareLoadFailedText =
            "フォルダーを読み込めませんでした。フォルダーが移動・削除されていないか確認してください。";

        /// <summary>
        /// 差分削除の確認ダイアログの実行ボタンの文言
        /// </summary>
        public const string MoveButtonLabel = "移動する";

        /// <summary>
        /// 差分削除の確認ダイアログのメッセージ ({0}: 移動対象の件数、{1}: 移動先の delete フォルダーのパス)
        /// </summary>
        public const string ConfirmMessageFormat =
            "JPGが存在しないRAWファイル {0} 件を、\n{1} に移動します。よろしいですか？";

        /// <summary>
        /// RAW を残すときの、差分削除の確認ダイアログのメッセージ ({0}: 移動対象の件数、{1}: 移動先の delete フォルダーのパス)
        /// </summary>
        public const string JpgConfirmMessageFormat =
            "RAWが存在しないJPGファイル {0} 件を、\n{1} に移動します。よろしいですか？";

        /// <summary>
        /// 比較したファイルの件数の表示 ({0}: JPG の件数、{1}: RAW の件数)
        /// </summary>
        public const string FileCountsFormat = "JPG {0} 件 / RAW {1} 件";

        /// <summary>
        /// 件数と移動対象の件数の表示 ({0}: ファイルの件数の表示、{1}: 移動対象の件数)
        /// </summary>
        public const string DiffSummaryFormat = "{0} / 移動対象 {1} 件";

        /// <summary>
        /// 件数と差分なしの表示 ({0}: ファイルの件数の表示、{1}: 差分が無いときのメッセージ)
        /// </summary>
        public const string NoDiffSummaryFormat = "{0} / {1}";

        /// <summary>
        /// 差分削除の実行結果のメッセージ ({0}: 移動した件数、{1}: 移動に失敗した件数)
        /// </summary>
        public const string MoveResultFormat = "{0} 件移動しました。(失敗: {1} 件)";
    }
}
