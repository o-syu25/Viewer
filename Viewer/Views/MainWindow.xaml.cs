/// <summary>
/// - MainWindow.xaml.cs
/// - MainWindowのコードビハインド
/// </summary>

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

using Viewer.Services;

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
        public MainWindowViewModel ViewModel { get; }


        /// <summary>
        /// コンストラクタ
        /// タイトルバー・アイコンの設定とキーボード入力の購読を行う
        /// </summary>
        /// <param name="windowService">ウィンドウの表示・管理を行うサービス</param>
        public MainWindow(IWindowService windowService)
        {
            // x:Bind が参照するため、画面の生成より先に ViewModel を作る
            ViewModel = new MainWindowViewModel(windowService);

            InitializeComponent();

            // タイトルバー領域までコンテンツを拡張し、独自のタイトルバーを使う
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            // ウィンドウアイコンを設定する
            AppWindow.SetIcon(AppIconPath);

            // キーボード操作をウィンドウ全体で受け取る
            Content.KeyDown += OnKeyDownHandler;

            // 起動時に最大化して表示する
            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.Maximize();
            }
        }


        /// <summary>
        /// キー入力のハンドラー
        /// 矢印キーで前後の画像に移動、Deleteキーでゴミ箱に移動する
        /// Ctrl+O でフォルダー選択ダイアログを開き、Ctrl+W でアプリを終了する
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

            // Ctrl+W: アプリを終了する
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.W)
            {
                ViewModel.ExitCommand.Execute(null);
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
