/// <summary>
/// - UiConstants.cs
/// - 画面表示に関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// 画面表示に関する定数
    /// </summary>
    public static class UiConstants
    {
        /// <summary>
        /// ウィンドウアイコンのパス
        /// </summary>
        public const string AppIconPath = "Assets/AppIcon.ico";

        /// <summary>
        /// フォルダー未選択時にフッターへ表示する文言
        /// </summary>
        public const string NoFolderText = "フォルダーが選択されていません";

        /// <summary>
        /// 画像未選択時にフッターへ表示する文言
        /// </summary>
        public const string NoImageText = "画像が選択されていません";

        /// <summary>
        /// フォルダー比較・リネームウィンドウで、フォルダー未選択時に表示する文言
        /// </summary>
        public const string UnselectedText = "未選択";

        /// <summary>
        /// 表示倍率 100% のときの DPI
        /// </summary>
        public const double BaseDpi = 96.0;

        /// <summary>
        /// 要素を表示するときの不透明度
        /// </summary>
        public const double VisibleOpacity = 1.0;

        /// <summary>
        /// 要素を隠すときの不透明度
        /// </summary>
        public const double HiddenOpacity = 0.0;

        /// <summary>
        /// 「エクスプローラーで開く」のダイアログタイトル
        /// </summary>
        public const string OpenInExplorerTitle = "エクスプローラーで開く";

        /// <summary>
        /// フォルダーをエクスプローラーで開けなかったときのメッセージ
        /// </summary>
        public const string OpenFolderFailedText =
            "フォルダーを開けませんでした。フォルダーが移動・削除されていないか確認してください。";

        /// <summary>
        /// 「フォルダーを開く」のダイアログタイトル
        /// </summary>
        public const string OpenFolderTitle = "フォルダーを開く";

        /// <summary>
        /// 選択したフォルダーに画像ファイルが無かったときのメッセージ (この後にフォルダーのパスを続ける)
        /// </summary>
        public const string NoImageFilesText =
            "選択したフォルダーには表示できる画像ファイルがありません。フォルダーは切り替えません。";

        /// <summary>
        /// 画像を読み込めなかったときに、画像の代わりに表示するメッセージ (この後にファイル名を続ける)
        /// </summary>
        public const string ImageLoadFailedText =
            "画像を読み込めませんでした。ファイルが壊れているか、未対応の形式の可能性があります。";

        /// <summary>
        /// 画像の削除 (delete フォルダーへの移動) のダイアログタイトル
        /// </summary>
        public const string DeleteImageTitle = "削除";

        /// <summary>
        /// 画像を delete フォルダーへ移動できなかったときのメッセージ
        /// </summary>
        public const string DeleteFailedText =
            "画像を delete フォルダーへ移動できませんでした。ファイルが使用中でないか、フォルダーに書き込めるか確認してください。";

        /// <summary>
        /// 差分削除のダイアログタイトル
        /// </summary>
        public const string DiffDeleteTitle = "差分削除";

        /// <summary>
        /// チェックした画像の一括削除 (delete フォルダーへの移動) のダイアログタイトル
        /// </summary>
        public const string BulkDeleteTitle = "一括削除";

        /// <summary>
        /// 一括削除の確認ダイアログのメッセージ ({0}: 移動する件数、{1}: 移動先の delete フォルダーのパス)
        /// </summary>
        public const string BulkDeleteConfirmFormat = "チェックした画像 {0} 件を、\n{1} に移動します。よろしいですか？";

        /// <summary>
        /// 一括削除の確認ダイアログの実行ボタンの文言
        /// </summary>
        public const string BulkDeleteButtonLabel = "移動する";

        /// <summary>
        /// 一括削除の実行結果のメッセージ ({0}: 移動した件数、{1}: 移動に失敗した件数)
        /// </summary>
        public const string BulkDeleteResultFormat = "{0} 件移動しました。(失敗: {1} 件)";

        /// <summary>
        /// フッターに表示する、チェックした画像の件数 ({0}: 件数)
        /// </summary>
        public const string CheckedCountFormat = "チェック {0} 件";

        /// <summary>
        /// ファイル名一覧の並び順の表示: ファイル名の昇順
        /// </summary>
        public const string SortNameAscendingText = "ファイル名 (昇順)";

        /// <summary>
        /// ファイル名一覧の並び順の表示: ファイル名の降順
        /// </summary>
        public const string SortNameDescendingText = "ファイル名 (降順)";

        /// <summary>
        /// ファイル名一覧の並び順の表示: チェック済みを先頭
        /// </summary>
        public const string SortCheckedFirstText = "チェック済みを先頭";

        /// <summary>
        /// ダイアログの「閉じる」ボタンの文言
        /// </summary>
        public const string CloseButtonLabel = "閉じる";

        /// <summary>
        /// ダイアログの「キャンセル」ボタンの文言
        /// </summary>
        public const string CancelButtonLabel = "キャンセル";
    }
}
