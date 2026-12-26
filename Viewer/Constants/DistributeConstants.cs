/// <summary>
/// - DistributeConstants.cs
/// - 振り分けウィンドウに関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// 振り分けウィンドウに関する定数
    /// </summary>
    public static class DistributeConstants
    {
        /// <summary>
        /// 振り分けウィンドウのタイトル
        /// </summary>
        public const string DistributeWindowTitle = "ファイルの振り分け";

        /// <summary>
        /// 振り分けウィンドウの幅 (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int DistributeWindowWidth = 900;

        /// <summary>
        /// 振り分けウィンドウの高さ (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int DistributeWindowHeight = 680;

        /// <summary>
        /// RAW の移動先のフォルダー名の既定値 (Sony の RAW の拡張子に合わせる。画面で変えられる)
        /// </summary>
        public const string DefaultRawFolderName = "ARW";

        /// <summary>
        /// JPG の移動先のフォルダー名の既定値
        /// </summary>
        public const string DefaultJpgFolderName = "JPG";

        /// <summary>
        /// 移動先の表示 ({0}: フォルダー名)
        /// </summary>
        public const string DestinationFormat = "{0}\\";

        /// <summary>
        /// プレビューの状態: 移動する
        /// </summary>
        public const string StatusMove = "移動";

        /// <summary>
        /// プレビューの状態: 移動先に同じ名前のファイルがあるため、連番を付けて移動する
        /// </summary>
        public const string StatusMoveRenamed = "同名あり (連番を付けて移動)";

        /// <summary>
        /// プレビューの状態: 移動先のフォルダー名が空
        /// </summary>
        public const string StatusNameEmpty = "フォルダー名が空です";

        /// <summary>
        /// プレビューの状態: 移動先のフォルダー名に使えない文字を含む
        /// </summary>
        public const string StatusNameInvalid = "フォルダー名に使用できない文字があります";

        /// <summary>
        /// プレビューの状態: RAW と JPG の移動先のフォルダー名が同じ
        /// </summary>
        public const string StatusNameSame = "RAW と JPG のフォルダー名が同じです";

        /// <summary>
        /// プレビューの状態: 移動先のフォルダー名と同じ名前のファイルがあり、フォルダーを作れない
        /// </summary>
        public const string StatusNameConflict = "同名のファイルがあるためフォルダーを作れません";

        /// <summary>
        /// フォルダー未選択のときの案内
        /// </summary>
        public const string SelectFolderText = "フォルダーを選択してください。";

        /// <summary>
        /// フォルダーを読み込めなかったときのメッセージ
        /// </summary>
        public const string FolderLoadFailedText =
            "フォルダーを読み込めませんでした。フォルダーが移動・削除されていないか確認してください。";

        /// <summary>
        /// プレビューの件数の表示 ({0}: RAW の件数、{1}: JPG の件数、{2}: 対象外の件数、{3}: エラーの件数)
        /// </summary>
        public const string DistributeSummaryFormat = "RAW {0} 件 / JPG {1} 件 / 対象外 {2} 件 / エラー {3} 件";

        /// <summary>
        /// 振り分けの実行結果のメッセージ ({0}: 移動した件数、{1}: 移動に失敗した件数)
        /// </summary>
        public const string DistributeResultFormat = "{0} 件移動しました。(失敗: {1} 件)";
    }
}
