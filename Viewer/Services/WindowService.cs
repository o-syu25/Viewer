/// <summary>
/// - WindowService.cs
/// - ウィンドウの表示・管理を行うサービス
/// </summary>

using Windows.Storage;

using Microsoft.UI.Xaml;

using Viewer.Views;
using Viewer.Views.Controls;

using static Viewer.Constants.CompareConstants;
using static Viewer.Constants.DistributeConstants;
using static Viewer.Constants.ImageCompareConstants;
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
        /// テーマの切り替えを行うサービス (開いたサブウィンドウにテーマを反映する)
        /// </summary>
        private readonly ThemeService _themeService;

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
        /// 開いているフォルダー比較ウィンドウ (開いていない場合は null)
        /// </summary>
        private SubWindow? _compareWindow;

        /// <summary>
        /// 開いている振り分けウィンドウ (開いていない場合は null)
        /// </summary>
        private SubWindow? _distributeWindow;

        /// <summary>
        /// 開いている2枚並べて比較するウィンドウ (開いていない場合は null)
        /// </summary>
        private SubWindow? _imageCompareWindow;

        /// <summary>
        /// 2枚並べて比較するウィンドウに貼り付けている UserControl (開いていない場合は null)
        /// </summary>
        private ImageCompareControl? _imageCompareControl;

        /// <summary>
        /// リネームウィンドウでファイル名を変更したときに、変更したフォルダーのパスを通知する
        /// </summary>
        public event Action<string>? FolderRenamed;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="themeService">テーマの切り替えを行うサービス</param>
        public WindowService(ThemeService themeService)
        {
            _themeService = themeService;
        }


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
        /// リネームウィンドウを開く (既に開いている場合は、フォルダーの設定を変えずに前面に出す)
        /// </summary>
        /// <param name="initialJpgFolder">JPG フォルダーの初期値 (メインウィンドウで開いているフォルダー。無ければ null)</param>
        public void ShowRenameWindow(StorageFolder? initialJpgFolder)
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
            _themeService.RegisterWindow(_renameWindow);
            _renameWindow.Activate();

            // メインウィンドウでフォルダーを開いていれば、JPG フォルダーの初期値にする
            if (initialJpgFolder is not null)
            {
                _ = _renameControl.ViewModel.SetJpgFolderAsync(initialJpgFolder);
            }
        }


        /// <summary>
        /// フォルダー比較ウィンドウを開く (既に開いている場合は、フォルダーの設定を変えずに前面に出す)
        /// </summary>
        /// <param name="initialJpgFolder">JPG フォルダーの初期値 (メインウィンドウで開いているフォルダー。無ければ null)</param>
        public void ShowCompareWindow(StorageFolder? initialJpgFolder)
        {
            if (_compareWindow is not null)
            {
                _compareWindow.Activate();
                return;
            }

            // フォルダー比較の UserControl を作り、SubWindow に貼り付けて表示する
            CompareControl compareControl = new();
            _compareWindow = new SubWindow(compareControl, CompareWindowTitle, CompareWindowWidth, CompareWindowHeight);
            _compareWindow.Closed += OnCompareWindowClosed;
            _themeService.RegisterWindow(_compareWindow);
            _compareWindow.Activate();

            // メインウィンドウでフォルダーを開いていれば、JPG フォルダーの初期値にする
            if (initialJpgFolder is not null)
            {
                _ = compareControl.ViewModel.SetJpgFolderAsync(initialJpgFolder);
            }
        }


        /// <summary>
        /// 2枚の画像を並べて比較するウィンドウを最大化して開く
        /// 既に開いている場合は、表示する画像を入れ替えて前面に出す (最大化の状態は変えない)
        /// </summary>
        /// <param name="leftPath">左に表示する画像のパス</param>
        /// <param name="rightPath">右に表示する画像のパス</param>
        public void ShowImageCompareWindow(string leftPath, string rightPath)
        {
            if (_imageCompareWindow is not null && _imageCompareControl is not null)
            {
                _ = _imageCompareControl.ViewModel.LoadAsync(leftPath, rightPath);
                _imageCompareWindow.Activate();
                return;
            }

            // 2枚並べて比較する UserControl を作り、SubWindow に貼り付けて最大化して表示する
            _imageCompareControl = new ImageCompareControl();
            _imageCompareWindow = new SubWindow(
                _imageCompareControl,
                ImageCompareWindowTitle,
                ImageCompareWindowWidth,
                ImageCompareWindowHeight
            );
            _imageCompareWindow.Closed += OnImageCompareWindowClosed;
            _themeService.RegisterWindow(_imageCompareWindow);
            _imageCompareWindow.Maximize();
            _imageCompareWindow.Activate();
            _ = _imageCompareControl.ViewModel.LoadAsync(leftPath, rightPath);
        }


        /// <summary>
        /// 振り分けウィンドウを開く (既に開いている場合は前面に出す)
        /// 開いた直後は、フォルダーは未選択にする
        /// </summary>
        public void ShowDistributeWindow()
        {
            if (_distributeWindow is not null)
            {
                _distributeWindow.Activate();
                return;
            }

            // 振り分けの UserControl を作り、SubWindow に貼り付けて表示する
            DistributeControl distributeControl = new();
            _distributeWindow = new SubWindow(
                distributeControl,
                DistributeWindowTitle,
                DistributeWindowWidth,
                DistributeWindowHeight
            );
            _distributeWindow.Closed += OnDistributeWindowClosed;
            _themeService.RegisterWindow(_distributeWindow);
            _distributeWindow.Activate();
        }


        /// <summary>
        /// 振り分けウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnDistributeWindowClosed(object sender, WindowEventArgs args)
        {
            _distributeWindow = null;
        }


        /// <summary>
        /// 2枚並べて比較するウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnImageCompareWindowClosed(object sender, WindowEventArgs args)
        {
            _imageCompareControl = null;
            _imageCompareWindow = null;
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
        /// フォルダー比較ウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnCompareWindowClosed(object sender, WindowEventArgs args)
        {
            _compareWindow = null;
        }


        /// <summary>
        /// メインウィンドウが閉じられるときに、開いているサブウィンドウを閉じる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnMainWindowClosed(object sender, WindowEventArgs args)
        {
            _renameWindow?.Close();
            _compareWindow?.Close();
            _distributeWindow?.Close();
            _imageCompareWindow?.Close();
        }
    }
}
