/// <summary>
/// - ISettingsService.cs
/// - 設定の保存・読み込みを行うサービスのインターフェース
/// </summary>

using Viewer.Enums;


namespace Viewer.Services
{
    /// <summary>
    /// 設定の保存・読み込みを行うサービス
    /// 設定を変えるとすぐに保存し、アプリの設定を使えない環境 (パッケージ外での実行など) では、
    /// 保存せずに、起動している間だけ値を持つ (エラーにはしない)
    /// テーマだけは、IThemeService が保存する
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>
        /// 既定の JPG フォルダー (ピクチャー\Viewer\JPG)
        /// </summary>
        string DefaultJpgFolder { get; }

        /// <summary>
        /// 既定の RAW フォルダー (ピクチャー\Viewer\RAW)
        /// </summary>
        string DefaultRawFolder { get; }

        /// <summary>
        /// 既定の振り分けのフォルダー (ピクチャー\Viewer)
        /// </summary>
        string DefaultDistributeFolder { get; }

        /// <summary>
        /// 起動時にメインウィンドウで開く JPG フォルダー。比較・リネームでも JPG フォルダーの初期値にする
        /// </summary>
        string JpgFolder { get; set; }

        /// <summary>
        /// 比較・リネームで RAW フォルダーの初期値にするフォルダー
        /// </summary>
        string RawFolder { get; set; }

        /// <summary>
        /// 振り分けで、フォルダーの初期値にするフォルダー
        /// </summary>
        string DistributeFolder { get; set; }

        /// <summary>
        /// ファイル名の一括変更の「検索する文字列」の既定値 (未設定は空)
        /// </summary>
        string RenameFindText { get; set; }

        /// <summary>
        /// ファイル名の一括変更の「任意の文字列」の既定値 (未設定は空)
        /// </summary>
        string RenamePrefix { get; set; }

        /// <summary>
        /// ファイル名の一括変更の「桁数」(連番) の既定値 (未設定は 3。1 から 9 の範囲に収める)
        /// </summary>
        int RenameDigits { get; set; }

        /// <summary>
        /// ファイル名一覧を表示するか (前回の表示状態。未設定は表示)
        /// </summary>
        bool IsFileListVisible { get; set; }

        /// <summary>
        /// メタデータを表示するか (前回の表示状態。未設定は表示)
        /// </summary>
        bool IsMetadataVisible { get; set; }

        /// <summary>
        /// ファイル名一覧の並び順 (前回の並び順。未設定は「ファイル名 (昇順)」)
        /// </summary>
        FileSortMode SortMode { get; set; }

        /// <summary>
        /// 最近開いたフォルダー (新しい順。最大 5 件。未設定は空)
        /// </summary>
        List<string> RecentFolders { get; set; }


        /// <summary>
        /// 保存したサブウィンドウの大きさを取得する (表示倍率 100% のときのピクセル数)
        /// </summary>
        /// <param name="windowName">ウィンドウの名前</param>
        /// <param name="defaultWidth">保存されていない場合の幅</param>
        /// <param name="defaultHeight">保存されていない場合の高さ</param>
        /// <returns>ウィンドウの幅と高さ</returns>
        (int Width, int Height) GetWindowSize(string windowName, int defaultWidth, int defaultHeight);


        /// <summary>
        /// サブウィンドウの大きさを保存する (表示倍率 100% のときのピクセル数)
        /// </summary>
        /// <param name="windowName">ウィンドウの名前</param>
        /// <param name="width">ウィンドウの幅</param>
        /// <param name="height">ウィンドウの高さ</param>
        void SetWindowSize(string windowName, int width, int height);


        /// <summary>
        /// 設定が既定のフォルダーのままのものについて、フォルダーが無ければ作成する (起動時に呼ぶ)
        /// ユーザーが選んだフォルダーが無い場合は、入力ミスで作ってしまわないよう、作成しない
        /// </summary>
        void EnsureDefaultFolders();
    }
}
