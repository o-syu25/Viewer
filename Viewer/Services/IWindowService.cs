/// <summary>
/// - IWindowService.cs
/// - ウィンドウの表示・管理を行うサービスのインターフェース
/// </summary>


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
        /// リネームウィンドウを開く (既に開いている場合は前面に出す)
        /// </summary>
        void ShowRenameWindow();


        /// <summary>
        /// アプリを終了する (メインウィンドウを閉じ、開いているサブウィンドウもまとめて閉じる)
        /// </summary>
        void Exit();
    }
}
