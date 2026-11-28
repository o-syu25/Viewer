/// <summary>
/// - WindowService.cs
/// - ウィンドウの表示・管理を行うサービス
/// </summary>

using Microsoft.UI.Xaml;

using Viewer.Views;


namespace Viewer.Services
{
    /// <summary>
    /// ウィンドウの表示・管理を行うサービス
    /// サブウィンドウを1つだけ開くようにし、メインウィンドウを閉じるときにまとめて閉じる
    /// </summary>
    public class WindowService : IWindowService
    {
        /// <summary>
        /// 開いているリネームウィンドウ (開いていない場合は null)
        /// </summary>
        private RenameWindow? _renameWindow;

        /// <summary>
        /// リネームウィンドウでファイル名を変更したときに、変更したフォルダーのパスを通知する
        /// </summary>
        public event Action<string>? FolderRenamed;


        /// <summary>
        /// メインウィンドウを登録する
        /// メインウィンドウが閉じられたときに、開いているサブウィンドウを閉じるようにする
        /// </summary>
        /// <param name="mainWindow">メインウィンドウ</param>
        public void AttachMainWindow(Window mainWindow)
        {
            mainWindow.Closed += OnMainWindowClosed;
        }


        /// <summary>
        /// リネームウィンドウを開く (既に開いている場合は前面に出す)
        /// </summary>
        public void ShowRenameWindow()
        {
            if (_renameWindow is not null)
            {
                _renameWindow.Activate();
                return;
            }

            _renameWindow = new RenameWindow();
            _renameWindow.ViewModel.Renamed += OnRenamed;
            _renameWindow.Closed += OnRenameWindowClosed;
            _renameWindow.Activate();
        }


        /// <summary>
        /// リネームが成功したときに、変更したフォルダーのパスを通知する
        /// </summary>
        /// <param name="folderPath">変更したフォルダーのパス</param>
        private void OnRenamed(string folderPath)
        {
            FolderRenamed?.Invoke(folderPath);
        }


        /// <summary>
        /// リネームウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnRenameWindowClosed(object sender, WindowEventArgs args)
        {
            if (_renameWindow is not null)
            {
                _renameWindow.ViewModel.Renamed -= OnRenamed;
            }

            _renameWindow = null;
        }


        /// <summary>
        /// メインウィンドウが閉じられるときに、開いているサブウィンドウを閉じる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnMainWindowClosed(object sender, WindowEventArgs args)
        {
            _renameWindow?.Close();
        }
    }
}
