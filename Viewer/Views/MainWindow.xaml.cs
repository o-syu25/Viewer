/// <summary>
/// - MainWindow.xaml.cs
/// - MainWindowのコードビハインド
/// </summary>

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

using Viewer.Services;

using Viewer.ViewModels;

using static Viewer.Constants.UiConstants;
using static Viewer.Constants.ZoomConstants;


namespace Viewer.Views
{
    /// <summary>
    /// アプリケーションのメインウィンドウ
    /// タイトルバーの下に、ヘッダー・メインパネル・フッターの UserControl を並べる
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        /// <summary>
        /// ヘッダー・メインパネル・フッターで共有する ViewModel
        /// </summary>
        public MainWindowViewModel ViewModel { get; }


        /// <summary>
        /// コンストラクタ
        /// 各 UserControl への ViewModel の設定、タイトルバー・アイコンの設定とキーボード入力の購読を行う
        /// </summary>
        /// <param name="windowService">ウィンドウの表示・管理を行うサービス</param>
        /// <param name="themeService">テーマの切り替えを行うサービス</param>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス</param>
        public MainWindow(IWindowService windowService, ThemeService themeService, ISettingsService settingsService)
        {
            ViewModel = new MainWindowViewModel(windowService, themeService, settingsService);

            InitializeComponent();

            // 前回選んだテーマで表示し、テーマを切り替えたときにも反映されるようにする
            themeService.RegisterWindow(this);

            // 各 UserControl の x:Bind は画面の読み込み時に値を取得するため、ウィンドウを表示する前に設定する
            Header.Initialize(ViewModel);
            FileList.Initialize(ViewModel);
            MainPanel.Initialize(ViewModel);
            Footer.Initialize(ViewModel);

            // 番号の入力を終えたら、矢印キーで続けて画像を切り替えられるよう画像表示部へフォーカスを戻す
            Footer.NumberInputFinished += OnNumberInputFinished;

            // タイトルバー領域までコンテンツを拡張し、独自のタイトルバーを使う
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            // ウィンドウアイコンを設定する
            AppWindow.SetIcon(AppIconPath);

            // キーボード操作をウィンドウ全体で受け取る
            Content.KeyDown += OnKeyDownHandler;

            // Space はファイル名一覧が先に処理してしまうため、処理済みのキー入力も受け取る形で登録する
            Content.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(OnCheckKeyDown), true);

            // ウィンドウを閉じるときに、開いているフォルダーの監視を終了する
            Closed += OnWindowClosed;

            // 起動時に最大化して表示する
            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.Maximize();
            }
        }


        /// <summary>
        /// ウィンドウが閉じられるときに、開いているフォルダーの監視を終了する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnWindowClosed(object sender, WindowEventArgs args)
        {
            ViewModel.StopWatching();
        }


        /// <summary>
        /// 番号の入力を終えたときに、画像表示部へフォーカスを戻す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnNumberInputFinished(object? sender, EventArgs e)
        {
            MainPanel.FocusImage();
        }


        /// <summary>
        /// Space キーで、表示中の画像のチェックを切り替える
        /// ファイル名一覧にフォーカスがあっても受け取れるよう、処理済みのキー入力も受け取る
        /// 文字の入力中・ボタンやドロップダウンの操作中は、それぞれの操作に Space を使う
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">キー入力のイベント引数</param>
        private void OnCheckKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key != Windows.System.VirtualKey.Space)
            {
                return;
            }

            object? focused = FocusManager.GetFocusedElement(Content.XamlRoot);
            if (focused is TextBox or ButtonBase or ComboBox)
            {
                return;
            }

            ViewModel.ToggleCurrentCheck();
            e.Handled = true;
        }


        /// <summary>
        /// キー入力のハンドラー
        /// 矢印キーで前後の画像、Home / End で先頭・最後の画像に移動、Deleteキーで delete フォルダーに移動する
        /// Ctrl+Delete でチェックした画像をまとめて delete フォルダーに移動する
        /// Space は OnCheckKeyDown で、表示中の画像のチェックを切り替える
        /// Ctrl+O でフォルダー選択ダイアログ、Ctrl+R でリネームウィンドウ、Ctrl+K でフォルダー比較ウィンドウを開く
        /// Ctrl+G で番号入力欄へ移動、Ctrl+L でファイル名一覧の表示/非表示を切り替え、Ctrl+W でアプリを終了する
        /// Ctrl+I でメタデータの表示/非表示を切り替え、F1 でショートカット一覧を開く
        /// Ctrl+D でチェックした2枚の画像を並べて比較し、Ctrl+Z で最後の削除・一括削除を元に戻す
        /// Ctrl+E でメタデータを CSV に出力し、Ctrl+Shift+T でテーマを切り替え、Ctrl+Shift+S で振り分けウィンドウを開く
        /// Ctrl+, で設定ウィンドウを開く、F5 でフォルダーを読み直して最新の状態に更新する
        /// Ctrl+A / Ctrl+Shift+A / Ctrl+Shift+I ですべてチェック・チェックをすべて外す・チェックを反転、
        /// Ctrl+Shift+C / Ctrl+Shift+M でチェックした画像をフォルダーへコピー・移動する
        /// Ctrl++ / Ctrl+- / Ctrl+0 で画像を拡大・縮小・ウィンドウに合わせる、Ctrl+1 で等倍にする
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

            // Shift キーが押されているかを取得する
            Windows.UI.Core.CoreVirtualKeyStates shiftState =
                Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
                    Windows.System.VirtualKey.Shift);
            bool isShiftDown = shiftState.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

            // Ctrl+Shift+T: テーマを切り替える (Windows の設定に合わせる -> ライト -> ダーク の順)
            if (isCtrlDown && isShiftDown && e.Key == Windows.System.VirtualKey.T)
            {
                ViewModel.CycleThemeCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Ctrl+Shift+S: RAW と JPG の振り分けウィンドウを開く
            if (isCtrlDown && isShiftDown && e.Key == Windows.System.VirtualKey.S)
            {
                ViewModel.OpenDistributeWindowCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // F5: フォルダーを読み直して、最新の状態に更新する (フォルダーを開いていない場合は何もしない)
            if (e.Key == Windows.System.VirtualKey.F5)
            {
                if (ViewModel.RefreshFolderCommand.CanExecute(null))
                {
                    ViewModel.RefreshFolderCommand.Execute(null);
                }

                e.Handled = true;
                return;
            }

            // Ctrl+,: 設定ウィンドウを開く
            if (isCtrlDown && !isShiftDown && e.Key == OemCommaKey)
            {
                ViewModel.OpenSettingsCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // F1: ショートカット一覧を開く
            if (e.Key == Windows.System.VirtualKey.F1)
            {
                _ = Header.ShowShortcutListAsync();
                e.Handled = true;
                return;
            }

            // Ctrl+I: メタデータの表示/非表示を切り替える (Ctrl+Shift+I はチェックを反転に使う)
            if (isCtrlDown && !isShiftDown && e.Key == Windows.System.VirtualKey.I)
            {
                ViewModel.ToggleMetadataCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Ctrl+E: メタデータを CSV に出力する (画像が無い・出力中の場合は何もしない)
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.E)
            {
                if (ViewModel.ExportMetadataCsvCommand.CanExecute(null))
                {
                    ViewModel.ExportMetadataCsvCommand.Execute(null);
                }

                e.Handled = true;
                return;
            }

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

            // Ctrl+R: リネームウィンドウを開く
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.R)
            {
                ViewModel.OpenRenameWindowCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Ctrl+K: フォルダー比較ウィンドウを開く (コピー・ペースト・カット・全選択と衝突しないキーにする)
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.K)
            {
                ViewModel.OpenCompareWindowCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Ctrl+D: チェックした2枚の画像を並べて比較する (2枚チェックしていない場合は何もしない)
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.D)
            {
                if (ViewModel.OpenImageCompareWindowCommand.CanExecute(null))
                {
                    ViewModel.OpenImageCompareWindowCommand.Execute(null);
                }

                e.Handled = true;
                return;
            }

            // Ctrl+G: フッターの番号入力欄へ移動する
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.G)
            {
                Footer.FocusNumberInput();
                e.Handled = true;
                return;
            }

            // Ctrl+L: ファイル名一覧の表示/非表示を切り替える
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.L)
            {
                ViewModel.ToggleFileListCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Ctrl++ / Ctrl+- / Ctrl+0: 画像の拡大・縮小・ウィンドウに合わせる (テンキーにも対応)
            if (isCtrlDown && (e.Key == OemPlusKey || e.Key == Windows.System.VirtualKey.Add))
            {
                ViewModel.ZoomInCommand.Execute(null);
                e.Handled = true;
                return;
            }

            if (isCtrlDown && (e.Key == OemMinusKey || e.Key == Windows.System.VirtualKey.Subtract))
            {
                ViewModel.ZoomOutCommand.Execute(null);
                e.Handled = true;
                return;
            }

            if (isCtrlDown
                && (e.Key == Windows.System.VirtualKey.Number0 || e.Key == Windows.System.VirtualKey.NumberPad0))
            {
                ViewModel.ResetZoomCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Ctrl+1: 等倍 (100%) で表示する (テンキーにも対応)
            if (isCtrlDown
                && (e.Key == Windows.System.VirtualKey.Number1 || e.Key == Windows.System.VirtualKey.NumberPad1))
            {
                ViewModel.ZoomActualSizeCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // 番号入力欄など文字の入力中は、矢印キー・Home・End・Delete・Ctrl+Z を文字の入力に使う
            // ボタン・ドロップダウン (並べ替えなど) を操作している間も、そのコントロールの操作に使う
            // (Space の扱いと同じ。フォーカスがある間の Delete で、意図せず画像を移動しないようにする)
            if (FocusManager.GetFocusedElement(Content.XamlRoot) is TextBox or ButtonBase or ComboBox)
            {
                return;
            }

            // チェックの操作 (番号入力欄の Ctrl+A は文字の全選択に使うため、文字の入力中は上で処理を終えている)
            // Ctrl+A: すべてチェック / Ctrl+Shift+A: チェックをすべて外す / Ctrl+Shift+I: チェックを反転
            // Ctrl+Shift+C / Ctrl+Shift+M: チェックした画像をフォルダーへコピー / 移動
            if (isCtrlDown && TryExecuteCheckShortcut(e.Key, isShiftDown))
            {
                e.Handled = true;
                return;
            }

            // Ctrl+Z: 最後の削除・一括削除を元に戻す (元に戻せるものが無い場合は何もしない)
            if (isCtrlDown && e.Key == Windows.System.VirtualKey.Z)
            {
                if (ViewModel.UndoDeleteCommand.CanExecute(null))
                {
                    ViewModel.UndoDeleteCommand.Execute(null);
                }

                e.Handled = true;
                return;
            }

            switch (e.Key)
            {
                // Home: 先頭の画像へ (画像の読み込みは待たない)
                case Windows.System.VirtualKey.Home:
                    _ = ViewModel.SelectFirstAsync();
                    e.Handled = true;
                    break;

                // End: 最後の画像へ
                case Windows.System.VirtualKey.End:
                    _ = ViewModel.SelectLastAsync();
                    e.Handled = true;
                    break;

                // 上・左矢印: 前の画像へ
                case Windows.System.VirtualKey.Up:
                case Windows.System.VirtualKey.Left:
                    _ = ViewModel.SelectPreviousAsync();
                    e.Handled = true;
                    break;

                // 下・右矢印: 次の画像へ
                case Windows.System.VirtualKey.Down:
                case Windows.System.VirtualKey.Right:
                    _ = ViewModel.SelectNextAsync();
                    e.Handled = true;
                    break;

                // Ctrl+Delete: チェックした画像をまとめて delete フォルダーへ移動 (チェックが無い場合は何もしない)
                // Delete: 表示中の画像を delete フォルダーへ移動
                case Windows.System.VirtualKey.Delete:
                    if (isCtrlDown)
                    {
                        ViewModel.DeleteCheckedCommand.Execute(null);
                    }
                    else
                    {
                        _ = ViewModel.DeleteSelectedAsync();
                    }

                    e.Handled = true;
                    break;
            }
        }


        /// <summary>
        /// Ctrl を押しながらのキーが、チェックの操作のショートカットであれば実行する
        /// (実行できない状態のとき (画像が無い・チェックが無いなど) は、何もせずに処理済みにする)
        /// </summary>
        /// <param name="key">押されたキー</param>
        /// <param name="isShiftDown">Shift キーが押されているか</param>
        /// <returns>チェックの操作のショートカットだった場合は true</returns>
        private bool TryExecuteCheckShortcut(Windows.System.VirtualKey key, bool isShiftDown)
        {
            System.Windows.Input.ICommand? command = (key, isShiftDown) switch
            {
                (Windows.System.VirtualKey.A, false) => ViewModel.CheckAllCommand,
                (Windows.System.VirtualKey.A, true) => ViewModel.ClearChecksCommand,
                (Windows.System.VirtualKey.I, true) => ViewModel.InvertChecksCommand,
                (Windows.System.VirtualKey.C, true) => ViewModel.CopyCheckedToFolderCommand,
                (Windows.System.VirtualKey.M, true) => ViewModel.MoveCheckedToFolderCommand,
                _ => null,
            };

            if (command is null)
            {
                return false;
            }

            if (command.CanExecute(null))
            {
                command.Execute(null);
            }

            return true;
        }
    }
}
