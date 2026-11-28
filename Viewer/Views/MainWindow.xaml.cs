/// <summary>
/// - MainWindow.xaml.cs
/// - MainWindowのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

using Viewer.ViewModels;

using static Viewer.Constants.UiConstants;


namespace Viewer.Views
{
    /// <summary>
    /// アプリケーションのメインウィンドウ
    /// Frame / Page を使わず、UI をこのウィンドウ上に直接配置する
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel
        /// </summary>
        public MainWindowViewModel ViewModel { get; } = new();

        /// <summary>
        /// 開いているリネームウィンドウ (開いていない場合は null)
        /// </summary>
        private RenameWindow? _renameWindow;


        /// <summary>
        /// コンストラクタ
        /// タイトルバー・アイコンの設定とキーボード入力の購読を行う
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();

            // タイトルバー領域までコンテンツを拡張し、独自のタイトルバーを使う
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            // ウィンドウアイコンを設定する
            AppWindow.SetIcon(AppIconPath);

            // キーボード操作をウィンドウ全体で受け取る
            Content.KeyDown += OnKeyDownHandler;

            // メインウィンドウを閉じるときに、リネームウィンドウも閉じる
            Closed += OnMainWindowClosed;
        }


        /// <summary>
        /// 「リネーム」メニューの「ファイル名の一括変更」が押されたときにリネームウィンドウを開く
        /// 既に開いている場合は、新しく開かずに前面へ出す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnRenameMenuClick(object sender, RoutedEventArgs e)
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
        /// リネームが成功したときに、現在開いているフォルダーであれば画像の一覧を読み込み直す
        /// </summary>
        /// <param name="folderPath">リネームしたフォルダーのパス</param>
        private void OnRenamed(string folderPath)
        {
            _ = ViewModel.ReloadIfCurrentFolderAsync(folderPath);
        }


        /// <summary>
        /// リネームウィンドウが閉じられたときに、保持している参照を破棄する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnRenameWindowClosed(object sender, WindowEventArgs args)
        {
            _renameWindow = null;
        }


        /// <summary>
        /// メインウィンドウが閉じられるときに、開いているリネームウィンドウを閉じる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnMainWindowClosed(object sender, WindowEventArgs args)
        {
            _renameWindow?.Close();
        }


        /// <summary>
        /// キー入力のハンドラー
        /// 矢印キーで前後の画像に移動、Deleteキーでゴミ箱に移動する
        /// Ctrl+O でフォルダー選択ダイアログを開く
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">キー入力のイベント引数</param>
        private void OnKeyDownHandler(object sender, KeyRoutedEventArgs e)
        {
            // Ctrl キーが押されているかを取得する
            Windows.UI.Core.CoreVirtualKeyStates ctrlState =
                Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
                    Windows.System.VirtualKey.Control);
            bool isCtrlDown = ctrlState.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

            // Ctrl+O: フォルダー選択ダイアログを開く
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.O)
            {
                ViewModel.PickFolderCommand.Execute(null);
                e.Handled = true;
                return;
            }

            switch (e.Key)
            {
                // 上・左矢印: 前の画像へ
                case Windows.System.VirtualKey.Up:
                case Windows.System.VirtualKey.Left:
                    ViewModel.SelectPrevious();
                    e.Handled = true;
                    break;

                // 下・右矢印: 次の画像へ
                case Windows.System.VirtualKey.Down:
                case Windows.System.VirtualKey.Right:
                    ViewModel.SelectNext();
                    e.Handled = true;
                    break;

                // Delete: 表示中の画像をゴミ箱へ移動
                case Windows.System.VirtualKey.Delete:
                    _ = ViewModel.DeleteSelectedAsync();
                    e.Handled = true;
                    break;
            }
        }
    }
}
