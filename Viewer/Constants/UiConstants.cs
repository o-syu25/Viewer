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
        /// 削除・一括削除を元に戻すダイアログのタイトル、元に戻せるものが無いときのメニューの文言
        /// </summary>
        public const string UndoText = "元に戻す";

        /// <summary>
        /// 1件の削除を元に戻すときのメニューの文言 ({0}: ファイル名)
        /// </summary>
        public const string UndoSingleFormat = "元に戻す: {0} の削除";

        /// <summary>
        /// 一括削除を元に戻すときのメニューの文言 ({0}: 移動した件数)
        /// </summary>
        public const string UndoBulkFormat = "元に戻す: 一括削除 ({0} 件)";

        /// <summary>
        /// 元に戻せなかったファイルがあったときのメッセージ
        /// ({0}: 戻した件数、{1}: 同じ名前のファイルがあるため戻さなかった件数、{2}: 見つからない・使用中などの件数)
        /// </summary>
        public const string UndoResultFormat =
            "{0} 件を元に戻しました。\n"
            + "元の場所に同じ名前のファイルがあるため戻さなかったファイル: {1} 件\n"
            + "見つからない・使用中などで戻せなかったファイル: {2} 件";

        /// <summary>
        /// 同じ名前のファイルがあって戻さなかったときに、メッセージの後に続ける案内
        /// (このアプリの削除で移動すると、その削除が新しい記録になり、先にそちらが元に戻るため、エクスプローラーでの操作を案内する)
        /// </summary>
        public const string UndoConflictHintText =
            "エクスプローラーで同じ名前のファイルを移動・削除してから、もう一度「元に戻す」を実行してください。";

        /// <summary>
        /// フォルダーの読み込みを始めたときに、フッターに表示する文言
        /// </summary>
        public const string FolderLoadingText = "画像を探しています...";

        /// <summary>
        /// フォルダーの読み込み中に、フッターに表示する進み具合 ({0}: 見つけた画像の件数)
        /// </summary>
        public const string FolderLoadProgressFormat = "画像を探しています ({0} 件)";

        /// <summary>
        /// 撮影日時順でフォルダーを開くときに、フッターに表示する進み具合 ({0}: 読み込んだ件数、{1}: 全体の件数)
        /// </summary>
        public const string DateTakenLoadProgressFormat = "撮影日時を読み込み中 {0} / {1}";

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
        /// ファイル名一覧の並び順の表示: 撮影日時の古い順
        /// </summary>
        public const string SortDateTakenText = "撮影日時 (古い順)";

        /// <summary>
        /// ファイル名一覧の並び順の表示: 撮影日時の新しい順
        /// </summary>
        public const string SortDateTakenDescendingText = "撮影日時 (新しい順)";

        /// <summary>
        /// ファイル名一覧の並び順の表示: 撮影日時順で、撮影日時を読み込んでいる間
        /// </summary>
        public const string SortDateTakenLoadingText = "撮影日時 (読み込み中...)";

        /// <summary>
        /// ファイル名一覧の右クリックの「削除」の確認メッセージ ({0}: ファイル名、{1}: 移動先の delete フォルダーのパス)
        /// </summary>
        public const string DeleteConfirmFormat = "「{0}」を、\n{1} に移動します。よろしいですか？";

        /// <summary>
        /// ファイル名一覧の右クリックの「削除」の確認ダイアログの実行ボタンの文言
        /// </summary>
        public const string DeleteConfirmButtonLabel = "移動する";

        /// <summary>
        /// 「エクスプローラーで表示」のダイアログタイトル
        /// </summary>
        public const string ShowInExplorerTitle = "エクスプローラーで表示";

        /// <summary>
        /// 画像をエクスプローラーで表示できなかったときのメッセージ
        /// </summary>
        public const string ShowInExplorerFailedText =
            "エクスプローラーで表示できませんでした。ファイルが移動・削除されていないか確認してください。";

        /// <summary>
        /// 「既定のアプリで開く」のダイアログタイトル
        /// </summary>
        public const string OpenWithDefaultAppTitle = "既定のアプリで開く";

        /// <summary>
        /// 画像を既定のアプリで開けなかったときのメッセージ
        /// </summary>
        public const string OpenWithDefaultAppFailedText =
            "画像を開けませんでした。ファイルが移動・削除されていないか、この形式を開けるアプリがあるか確認してください。";

        /// <summary>
        /// 「プログラムから開く」のダイアログタイトル
        /// </summary>
        public const string OpenWithAppPickerTitle = "プログラムから開く";

        /// <summary>
        /// クリップボードにコピーできなかったときのダイアログタイトル
        /// </summary>
        public const string CopyTitle = "コピー";

        /// <summary>
        /// クリップボードにコピーできなかったときのメッセージ
        /// </summary>
        public const string CopyFailedText = "クリップボードにコピーできませんでした。もう一度お試しください。";

        /// <summary>
        /// 画像のコピーで、チェックした画像をまとめてコピーする件数
        /// (この件数以上チェックしている場合はチェックした画像を、それ未満の場合は表示中の画像をコピーする)
        /// </summary>
        public const int MultipleCheckCount = 2;

        /// <summary>
        /// 画像をクリップボードにコピーできなかったときのメッセージ
        /// </summary>
        public const string CopyImageFailedText =
            "画像をコピーできませんでした。ファイルが移動・削除されていないか確認して、もう一度お試しください。";

        /// <summary>
        /// ファイルメニューの「最近開いたフォルダー」で、履歴が無いときに表示する文言 (押せない項目にする)
        /// </summary>
        public const string NoRecentFoldersText = "(履歴はありません)";

        /// <summary>
        /// ファイルメニューの「最近開いたフォルダー」の、履歴を消す項目の文言
        /// </summary>
        public const string ClearRecentFoldersText = "履歴を消去";

        /// <summary>
        /// 最近開いたフォルダーを開けなかったときのメッセージ ({0}: フォルダーのパス)
        /// </summary>
        public const string RecentFolderMissingFormat =
            "フォルダーを開けませんでした。フォルダーが移動・削除されていないか確認してください。"
            + "このフォルダーは履歴から外しました。\n{0}";

        /// <summary>
        /// 「最新の状態に更新」で、フォルダーを読み込めなかったときのダイアログタイトル
        /// </summary>
        public const string RefreshFolderTitle = "最新の状態に更新";

        /// <summary>
        /// チェックした画像のコピーのダイアログタイトル
        /// </summary>
        public const string CopyCheckedTitle = "チェックした画像をコピー";

        /// <summary>
        /// チェックした画像の移動のダイアログタイトル
        /// </summary>
        public const string MoveCheckedTitle = "チェックした画像を移動";

        /// <summary>
        /// チェックした画像のコピーの結果 ({0}: コピーした件数、{1}: 失敗した件数、{2}: コピー先のフォルダー)
        /// </summary>
        public const string CopyCheckedResultFormat = "{0} 件コピーしました。(失敗: {1} 件)\n{2}";

        /// <summary>
        /// チェックした画像の移動の結果 ({0}: 移動した件数、{1}: 失敗した件数、{2}: 移動先のフォルダー)
        /// </summary>
        public const string MoveCheckedResultFormat = "{0} 件移動しました。(失敗: {1} 件)\n{2}";

        /// <summary>
        /// コピー・移動先に、開いているフォルダーを選んだときのメッセージ
        /// </summary>
        public const string SameFolderSelectedText =
            "開いているフォルダーと同じフォルダーは選べません。別のフォルダーを選んでください。";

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
