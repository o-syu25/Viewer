/// <summary>
/// - HeaderControl.xaml.cs
/// - HeaderControlのコードビハインド
/// </summary>

using Windows.ApplicationModel;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Viewer.Helpers;

using Viewer.ViewModels;

using static Viewer.Constants.AppInfoConstants;
using static Viewer.Constants.ShortcutConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// メインウィンドウのヘッダー (メニューバー) の UserControl
    /// </summary>
    public sealed partial class HeaderControl : UserControl
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel (MainWindow の ViewModel を共有する)
        /// </summary>
        public MainWindowViewModel ViewModel { get; private set; } = null!;

        /// <summary>
        /// ショートカット一覧を表示中か (F1 を続けて押しても二重に開かないようにする)
        /// </summary>
        private bool _isShortcutListOpen = false;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        public HeaderControl()
        {
            InitializeComponent();
        }


        /// <summary>
        /// ViewModel を設定する
        /// x:Bind は画面の読み込み時に値を取得するため、MainWindow を表示する前に呼ぶ
        /// </summary>
        /// <param name="viewModel">MainWindow の ViewModel</param>
        public void Initialize(MainWindowViewModel viewModel)
        {
            ViewModel = viewModel;
        }


        /// <summary>
        /// ショートカット一覧のダイアログを表示する (ヘルプメニュー / F1)
        /// 表示するだけの画面なので、ViewModel を通さずに画面側で開く
        /// </summary>
        public async Task ShowShortcutListAsync()
        {
            if (_isShortcutListOpen)
            {
                return;
            }

            _isShortcutListOpen = true;
            try
            {
                ContentDialog dialog = new()
                {
                    Title = ShortcutListTitle,
                    Content = new ShortcutListControl(),
                    CloseButtonText = CloseButtonLabel,
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = XamlRoot,
                    RequestedTheme = DialogThemeHelper.GetTheme(XamlRoot),
                };

                await dialog.ShowAsync();
            }
            catch (Exception)
            {
                // 別のダイアログを表示中の場合は、同時に開けないため何もしない
            }
            finally
            {
                _isShortcutListOpen = false;
            }
        }


        /// <summary>
        /// ヘルプメニューの「ショートカット一覧」が押されたときに、ショートカット一覧を表示する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private async void OnShortcutListClick(object sender, RoutedEventArgs e)
        {
            await ShowShortcutListAsync();
        }


        /// <summary>
        /// ヘルプメニューの「バージョン情報」が押されたときに、アプリ名とバージョンを表示する
        /// 表示するだけの画面なので、ViewModel を通さずに画面側で開く
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private async void OnVersionInfoClick(object sender, RoutedEventArgs e)
        {
            // 問い合わせなどでバージョンを伝えられるよう、文字を選択してコピーできるようにする
            TextBlock content = new()
            {
                Text = string.Format(VersionInfoFormat, AppName, GetVersionText()),
                IsTextSelectionEnabled = true,
            };

            ContentDialog dialog = new()
            {
                Title = VersionInfoTitle,
                Content = content,
                CloseButtonText = CloseButtonLabel,
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot,
                RequestedTheme = DialogThemeHelper.GetTheme(XamlRoot),
            };

            try
            {
                await dialog.ShowAsync();
            }
            catch (Exception)
            {
                // 別のダイアログを表示中の場合は、同時に開けないため何もしない
            }
        }


        /// <summary>
        /// アプリのバージョンを取得する (Package.appxmanifest の Identity の Version)
        /// </summary>
        /// <returns>バージョンの文字列 (パッケージとして実行していないなどで取得できない場合は「不明」)</returns>
        private static string GetVersionText()
        {
            try
            {
                PackageVersion version = Package.Current.Id.Version;
                return string.Format(
                    VersionNumberFormat,
                    version.Major,
                    version.Minor,
                    version.Build,
                    version.Revision
                );
            }
            catch (Exception)
            {
                // パッケージの情報が無い場合は、誤ったバージョンを見せないよう「不明」と表示する
                return UnknownVersionText;
            }
        }
    }
}
