/// <summary>
/// - WindowService.cs
/// - ウィンドウの表示・管理を行うサービス
/// </summary>

using Microsoft.UI.Xaml;

using Viewer.Views;
using Viewer.Views.Controls;

using static Viewer.Constants.RenameConstants;


namespace Viewer.Services
{
    /// <summary>
    /// ウィンドウの表示・管理を行うサービス
    /// サブウィンドウを1つだけ開くようにし、メインウィンドウを閉じるときにまとめて閉じる
    /// </summary>
    public class WindowService : IWindowService
    {
        /// <summary>
        /// メインウィンドウ (登録前は null)
        /// </summary>
        private Window? _mainWindow;

        /// <summary>
        /// 開いているリネームウィンドウ (開いていない場合は null)
        /// </summary>
        private SubWindow? _renameWindow;

        /// <summary>
        /// リネームウィンドウに貼り付けている UserControl (開いていない場合は null)
        /// </summary>
        private RenameControl? _renameControl;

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
            _mainWindow = mainWindow;
            mainWindow.Closed += OnMainWindowClosed;
        }


        /// <summary>
        /// アプリを終了する (メインウィンドウを閉じ、開いているサブウィンドウもまとめて閉じる)
        /// </summary>
        public void Exit()
        {
            // メインウィンドウを閉じると OnMainWindowClosed でサブウィンドウも閉じ、アプリが終了する
            _mainWindow?.Close();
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

            // リネームの UserControl を作り、SubWindow に貼り付けて表示する
            _renameControl = new RenameControl();
            _renameControl.ViewModel.Renamed += OnRenamed;

            _renameWindow = new SubWindow(_renameControl, RenameWindowTitle, RenameWindowWidth, RenameWindowHeight);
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
            if (_renameControl is not null)
            {
                _renameControl.ViewModel.Renamed -= OnRenamed;
            }

            _renameControl = null;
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
