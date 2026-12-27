/// <summary>
/// - IWindowService.cs
/// - ウィンドウの表示・管理を行うサービスのインターフェース
/// </summary>

using Windows.Storage;


namespace Viewer.Services
{
    /// <summary>
    /// ウィンドウの表示・管理を行うサービス
    /// ViewModel はこのインターフェースを通してウィンドウを開き、Views を直接参照しない
    /// </summary>
    public interface IWindowService
    {
        /// <summary>
        /// リネームウィンドウでファイル名を変更したときに、変更したフォルダーのパスを通知する
        /// </summary>
        event Action<string>? FolderRenamed;

        /// <summary>
        /// 2枚並べて比較で「左を残す」「右を残す」が押されたときに、残さない方の画像のパスを通知する
        /// (メインウィンドウで delete フォルダーへ移動する。確認は比較ウィンドウで済んでいる)
        /// </summary>
        event Action<string>? ImageDeleteRequested;

        /// <summary>
        /// 2枚並べて比較のウィンドウが閉じられたことを通知する (メインウィンドウでチェックを外すために使う)
        /// </summary>
        event Action? ImageCompareWindowClosed;


        /// <summary>
        /// リネームウィンドウを開く (既に開いている場合は、フォルダーの設定を変えずに前面に出す)
        /// </summary>
        /// <param name="initialJpgFolder">JPG フォルダーの初期値 (メインウィンドウで開いているフォルダー。無ければ null)</param>
        void ShowRenameWindow(StorageFolder? initialJpgFolder);


        /// <summary>
        /// フォルダー比較ウィンドウを開く (既に開いている場合は、フォルダーの設定を変えずに前面に出す)
        /// </summary>
        /// <param name="initialJpgFolder">JPG フォルダーの初期値 (メインウィンドウで開いているフォルダー。無ければ null)</param>
        void ShowCompareWindow(StorageFolder? initialJpgFolder);


        /// <summary>
        /// 2枚の画像を並べて比較するウィンドウを最大化して開く
        /// 既に開いている場合は、表示する画像を入れ替えて前面に出す
        /// </summary>
        /// <param name="leftPath">左に表示する画像のパス</param>
        /// <param name="rightPath">右に表示する画像のパス</param>
        void ShowImageCompareWindow(string leftPath, string rightPath);


        /// <summary>
        /// 振り分けウィンドウを開く (既に開いている場合は前面に出す)
        /// 開いた直後は、設定の振り分けのフォルダーを選択済みにする
        /// </summary>
        void ShowDistributeWindow();


        /// <summary>
        /// 設定ウィンドウを開く (既に開いている場合は前面に出す)
        /// </summary>
        void ShowSettingsWindow();


        /// <summary>
        /// アプリを終了する (メインウィンドウを閉じ、開いているサブウィンドウもまとめて閉じる)
        /// </summary>
        void Exit();
    }
}
