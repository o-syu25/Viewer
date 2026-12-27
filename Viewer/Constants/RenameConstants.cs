/// <summary>
/// - RenameConstants.cs
/// - リネームウィンドウに関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// リネームウィンドウに関する定数
    /// </summary>
    public static class RenameConstants
    {
        /// <summary>
        /// 変更方法「置き換え」のインデックス
        /// </summary>
        public const int ReplaceModeIndex = 0;

        /// <summary>
        /// 変更方法「任意の文字列 + 連番」のインデックス
        /// </summary>
        public const int SequenceModeIndex = 1;

        /// <summary>
        /// 連番の開始番号の既定値
        /// </summary>
        public const int DefaultStartNumber = 1;

        /// <summary>
        /// 連番の最小の開始番号
        /// </summary>
        public const int MinStartNumber = 0;

        /// <summary>
        /// 連番の桁数の既定値
        /// </summary>
        public const int DefaultDigits = 3;

        /// <summary>
        /// 連番の桁数の下限
        /// </summary>
        public const int MinDigits = 1;

        /// <summary>
        /// 連番の桁数の上限
        /// </summary>
        public const int MaxDigits = 9;

        /// <summary>
        /// 連番の桁数を揃えるときに埋める文字
        /// </summary>
        public const char PadChar = '0';

        /// <summary>
        /// 名前の入れ替わりによる衝突を避けるための、一時的なファイル名の末尾
        /// </summary>
        public const string TempFileSuffix = ".renametmp";

        /// <summary>
        /// 一時的なファイル名に使う GUID の書式 (ハイフンなし)
        /// </summary>
        public const string GuidFormat = "N";

        /// <summary>
        /// リネームウィンドウのタイトル
        /// </summary>
        public const string RenameWindowTitle = "ファイル名の一括変更";

        /// <summary>
        /// リネームウィンドウの幅 (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int RenameWindowWidth = 1120;

        /// <summary>
        /// リネームウィンドウの高さ (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int RenameWindowHeight = 720;

        /// <summary>
        /// プレビューの状態: 名前が変更される
        /// </summary>
        public const string StatusRename = "変更";

        /// <summary>
        /// プレビューの状態: 名前が変わらない
        /// </summary>
        public const string StatusNoChange = "変更なし";

        /// <summary>
        /// プレビューの状態: JPG に対応する RAW が無い (両方のフォルダーを選択した場合)
        /// </summary>
        public const string StatusNoRaw = "対応するRAWがありません";

        /// <summary>
        /// プレビューの状態: RAW に対応する JPG が無い (両方のフォルダーを選択した場合)
        /// </summary>
        public const string StatusNoJpg = "対応するJPGがありません";

        /// <summary>
        /// プレビューの状態: 変更後の名前が空
        /// </summary>
        public const string StatusEmpty = "名前が空です";

        /// <summary>
        /// プレビューの状態: ファイル名に使えない文字を含む
        /// </summary>
        public const string StatusInvalid = "使用できない文字があります";

        /// <summary>
        /// プレビューの状態: 変更後の名前が他のファイルと重複する
        /// </summary>
        public const string StatusDuplicate = "名前が重複しています";

        /// <summary>
        /// プレビューの状態: 変更後の名前のファイルが既に存在する
        /// </summary>
        public const string StatusExists = "同名のファイルが存在します";

        /// <summary>
        /// プレビューの状態: 連番が大きすぎる (開始番号 + 件数が、番号の上限を超える)
        /// </summary>
        public const string StatusNumberTooLarge = "番号が大きすぎます (開始番号を小さくしてください)";

        /// <summary>
        /// 連番の番号の上限 (開始番号 + 件数 - 1 がこれを超える場合はエラーにする)
        /// </summary>
        public const long MaxSequenceNumber = int.MaxValue;

        /// <summary>
        /// リネームに失敗し、元の名前へ戻した場合のメッセージ ({0}: 名前を変更できなかったファイルの、元の名前)
        /// </summary>
        public const string RenameFailedFormat =
            "「{0}」の名前を変更できなかったため、変更済みのファイルを元の名前に戻しました。"
            + "ほかのアプリで使用中でないか確認してください。";

        /// <summary>
        /// リネームに失敗し、元の名前にも戻せなかった場合のメッセージ
        /// ({0}: 名前を変更できなかったファイル、{1}: 戻せなかった件数、{2}: 戻せなかったファイルの一覧)
        /// </summary>
        public const string RestoreFailedFormat =
            "「{0}」の名前を変更できず、元の名前に戻せないファイルが {1} 件あります。フォルダーを確認してください。\n{2}";

        /// <summary>
        /// 元の名前に戻せなかったファイル1件分の表示 ({0}: 元の名前、{1}: 今の名前)
        /// </summary>
        public const string RestoreFailedItemFormat = "{0} (今の名前: {1})";

        /// <summary>
        /// 元の名前に戻せなかったファイルの一覧に表示する件数 (これより多い分は件数だけを表示する)
        /// </summary>
        public const int MaxRestoreFailedItems = 10;

        /// <summary>
        /// 元の名前に戻せなかったファイルが一覧に表示しきれないときの表示 ({0}: 表示しきれなかった件数)
        /// </summary>
        public const string RestoreFailedMoreFormat = "ほか {0} 件";

        /// <summary>
        /// リネームの対象のフォルダーを読み込めなかったときのメッセージ
        /// </summary>
        public const string RenameFolderLoadFailedText =
            "フォルダーを読み込めませんでした。フォルダーが移動・削除されていないか確認してください。";

        /// <summary>
        /// プレビューの件数の表示 ({0}: 対象の件数、{1}: 変更する件数、{2}: エラーの件数)
        /// </summary>
        public const string RenameSummaryFormat = "対象 {0} 件 / 変更 {1} 件 / エラー {2} 件";

        /// <summary>
        /// リネームの実行結果のメッセージ ({0}: 名前を変更した件数)
        /// </summary>
        public const string RenameResultFormat = "{0} 件の名前を変更しました。";
    }
}
