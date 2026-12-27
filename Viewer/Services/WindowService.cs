/// <summary>
/// - WindowService.cs
/// - ウィンドウの表示・管理を行うサービス
/// </summary>

using Windows.Storage;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Viewer.Helpers;

using Viewer.Views;
using Viewer.Views.Controls;

using static Viewer.Constants.CompareConstants;
using static Viewer.Constants.DistributeConstants;
using static Viewer.Constants.ImageCompareConstants;
using static Viewer.Constants.RenameConstants;
using static Viewer.Constants.SettingsConstants;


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
        /// 設定の保存・読み込みを行うサービス (サブウィンドウを開くときの、フォルダー・文字列の初期値に使う)
        /// </summary>
        private readonly ISettingsService _settingsService;

        /// <summary>
        /// 開いている設定ウィンドウ (開いていない場合は null)
        /// </summary>
        private SubWindow? _settingsWindow;

        /// <summary>
        /// 設定ウィンドウに貼り付けている UserControl (開いていない場合は null)
        /// </summary>
        private SettingsControl? _settingsControl;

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
        /// 2枚並べて比較で「左を残す」「右を残す」が押されたときに、残さない方の画像のパスを通知する
        /// </summary>
        public event Action<string>? ImageDeleteRequested;

        /// <summary>
        /// 2枚並べて比較のウィンドウが閉じられたことを通知する
        /// </summary>
        public event Action? ImageCompareWindowClosed;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="themeService">テーマの切り替えを行うサービス</param>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス</param>
        public WindowService(ThemeService themeService, ISettingsService settingsService)
        {
            _themeService = themeService;
            _settingsService = settingsService;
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
        /// JPG フォルダーは、メインウィンドウで開いているフォルダー (無ければ設定の JPG フォルダー)、
        /// RAW フォルダーは設定の RAW フォルダーを初期値にする。入力欄には、設定のデフォルト文字列を入れる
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
            _renameControl = new RenameControl(_settingsService);
            _renameControl.ViewModel.Renamed += OnRenamed;

            _renameWindow = CreateSubWindow(
                _renameControl,
                RenameWindowTitle,
                RenameWindowName,
                RenameWindowWidth,
                RenameWindowHeight
            );
            _renameWindow.Closed += OnRenameWindowClosed;
            _themeService.RegisterWindow(_renameWindow);
            _renameWindow.Activate();

            // 入力欄の初期値を、設定のデフォルト文字列にする (画面で変えても、設定は変わらない)
            _renameControl.ViewModel.ApplyDefaults(
                _settingsService.RenameFindText,
                _settingsService.RenamePrefix,
                _settingsService.RenameDigits
            );
            _ = SetInitialFoldersAsync(initialJpgFolder, _renameControl.ViewModel.SetFoldersAsync);
        }


        /// <summary>
        /// 比較・リネームのウィンドウに、フォルダーの初期値を設定する
        /// JPG フォルダーは、メインウィンドウで開いているフォルダー (無ければ設定の JPG フォルダー)、
        /// RAW フォルダーは設定の RAW フォルダー。設定のフォルダーが無い場合は、未選択のままにする
        /// </summary>
        /// <param name="openedFolder">メインウィンドウで開いているフォルダー (無ければ null)</param>
        /// <param name="setFolders">JPG フォルダーと RAW フォルダーを設定する処理</param>
        private async Task SetInitialFoldersAsync(
            StorageFolder? openedFolder,
            Func<StorageFolder?, StorageFolder?, Task> setFolders
        )
        {
            StorageFolder? jpgFolder = openedFolder
                ?? await FolderHelper.GetFolderOrNullAsync(_settingsService.JpgFolder);
            StorageFolder? rawFolder = await FolderHelper.GetFolderOrNullAsync(_settingsService.RawFolder);
            if (jpgFolder is not null || rawFolder is not null)
            {
                await setFolders(jpgFolder, rawFolder);
            }
        }


        /// <summary>
        /// フォルダー比較ウィンドウを開く (既に開いている場合は、フォルダーの設定を変えずに前面に出す)
        /// JPG フォルダーは、メインウィンドウで開いているフォルダー (無ければ設定の JPG フォルダー)、
        /// RAW フォルダーは設定の RAW フォルダーを初期値にする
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
            CompareControl compareControl = new(_settingsService);
            _compareWindow = CreateSubWindow(
                compareControl,
                CompareWindowTitle,
                CompareWindowName,
                CompareWindowWidth,
                CompareWindowHeight
            );
            _compareWindow.Closed += OnCompareWindowClosed;
            _themeService.RegisterWindow(_compareWindow);
            _compareWindow.Activate();

            _ = SetInitialFoldersAsync(initialJpgFolder, compareControl.ViewModel.SetFoldersAsync);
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
            _imageCompareControl.DeleteRequested += OnImageCompareDeleteRequested;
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
        /// 開いた直後は、設定の振り分けのフォルダーを選択済みにする (無い場合は未選択)
        /// </summary>
        public void ShowDistributeWindow()
        {
            if (_distributeWindow is not null)
            {
                _distributeWindow.Activate();
                return;
            }

            // 振り分けの UserControl を作り、SubWindow に貼り付けて表示する
            DistributeControl distributeControl = new(_settingsService);
            _distributeWindow = CreateSubWindow(
                distributeControl,
                DistributeWindowTitle,
                DistributeWindowName,
                DistributeWindowWidth,
                DistributeWindowHeight
            );
            _distributeWindow.Closed += OnDistributeWindowClosed;
            _themeService.RegisterWindow(_distributeWindow);
            _distributeWindow.Activate();

            _ = SetInitialDistributeFolderAsync(distributeControl);
        }


        /// <summary>
        /// 振り分けウィンドウに、設定の振り分けのフォルダーを初期値として設定する (フォルダーが無い場合は未選択のまま)
        /// </summary>
        /// <param name="distributeControl">振り分け画面</param>
        private async Task SetInitialDistributeFolderAsync(DistributeControl distributeControl)
        {
            StorageFolder? folder = await FolderHelper.GetFolderOrNullAsync(_settingsService.DistributeFolder);
            if (folder is not null)
            {
                await distributeControl.ViewModel.SetFolderAsync(folder);
            }
        }


        /// <summary>
        /// 設定ウィンドウを開く (既に開いている場合は前面に出す)
        /// </summary>
        public void ShowSettingsWindow()
        {
            if (_settingsWindow is not null)
            {
                _settingsWindow.Activate();
                return;
            }

            // 設定の UserControl を作り、SubWindow に貼り付けて表示する
            _settingsControl = new SettingsControl(_settingsService, _themeService);
            _settingsWindow = CreateSubWindow(
                _settingsControl,
                SettingsWindowTitle,
                SettingsWindowName,
                SettingsWindowWidth,
                SettingsWindowHeight
            );
            _settingsWindow.Closed += OnSettingsWindowClosed;
            _themeService.RegisterWindow(_settingsWindow);
            _settingsWindow.Activate();
        }


        /// <summary>
        /// 設定ウィンドウが閉じられたときに、テーマの変更の受け取りをやめて、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnSettingsWindowClosed(object sender, WindowEventArgs args)
        {
            SaveWindowSize(sender, SettingsWindowName);
            _settingsControl?.ViewModel.Dispose();
            _settingsControl = null;
            _settingsWindow = null;
        }


        /// <summary>
        /// 振り分けウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnDistributeWindowClosed(object sender, WindowEventArgs args)
        {
            SaveWindowSize(sender, DistributeWindowName);
            _distributeWindow = null;
        }


        /// <summary>
        /// 2枚並べて比較するウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnImageCompareWindowClosed(object sender, WindowEventArgs args)
        {
            if (_imageCompareControl is not null)
            {
                _imageCompareControl.DeleteRequested -= OnImageCompareDeleteRequested;
            }

            _imageCompareControl = null;
            _imageCompareWindow = null;

            // 比較し終えたチェックを、メインウィンドウで外す
            ImageCompareWindowClosed?.Invoke();
        }


        /// <summary>
        /// 2枚並べて比較で、残さない方の画像の移動を頼まれたときに、メインウィンドウへ通知する
        /// </summary>
        /// <param name="path">移動する画像のパス</param>
        private void OnImageCompareDeleteRequested(string path)
        {
            ImageDeleteRequested?.Invoke(path);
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
            SaveWindowSize(sender, RenameWindowName);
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
            SaveWindowSize(sender, CompareWindowName);
            _compareWindow = null;
        }


        /// <summary>
        /// サブウィンドウを、前回閉じたときの大きさ (保存されていなければ既定の大きさ) で作る
        /// </summary>
        /// <param name="content">貼り付ける UserControl</param>
        /// <param name="title">ウィンドウのタイトル</param>
        /// <param name="windowName">大きさを保存するときのウィンドウの名前</param>
        /// <param name="defaultWidth">既定の幅 (表示倍率 100% のときのピクセル数)</param>
        /// <param name="defaultHeight">既定の高さ (表示倍率 100% のときのピクセル数)</param>
        /// <returns>作ったサブウィンドウ</returns>
        private SubWindow CreateSubWindow(
            UserControl content,
            string title,
            string windowName,
            int defaultWidth,
            int defaultHeight
        )
        {
            (int width, int height) = _settingsService.GetWindowSize(windowName, defaultWidth, defaultHeight);
            return new SubWindow(content, title, width, height);
        }


        /// <summary>
        /// 閉じるサブウィンドウの大きさを保存する (最大化・最小化している場合は保存しない)
        /// </summary>
        /// <param name="sender">閉じるサブウィンドウ</param>
        /// <param name="windowName">大きさを保存するときのウィンドウの名前</param>
        private void SaveWindowSize(object sender, string windowName)
        {
            if (sender is SubWindow window && window.GetRestoredSize() is { } size)
            {
                _settingsService.SetWindowSize(windowName, size.Width, size.Height);
            }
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
            _settingsWindow?.Close();
            _imageCompareWindow?.Close();
        }
    }
}
