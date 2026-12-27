/// <summary>
/// - CompareControl.xaml.cs
/// - CompareControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Viewer.Helpers;

using Viewer.Services;

using Viewer.ViewModels.Controls;

using static Viewer.Constants.CompareConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// JPG フォルダーと RAW フォルダーを比較し、差分の RAW を delete フォルダーへ移動する UserControl
    /// SubWindow に貼り付けて、メインウィンドウとは別のウィンドウとして表示する
    /// </summary>
    public sealed partial class CompareControl : UserControl, ISubWindowContent
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel
        /// </summary>
        public CompareViewModel ViewModel { get; }

        /// <summary>
        /// ウィンドウを閉じるよう SubWindow に依頼する
        /// </summary>
        public event EventHandler? CloseRequested;


        /// <summary>
        /// コンストラクタ
        /// x:Bind は画面の読み込み時に値を取得するため、ViewModel は InitializeComponent の前に作る
        /// </summary>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス (「設定値に戻す」で使う)</param>
        public CompareControl(ISettingsService settingsService)
        {
            ViewModel = new CompareViewModel(settingsService);
            InitializeComponent();

            // フォルダーをエクスプローラーで開けなかったときに、ダイアログで知らせる
            ViewModel.OpenFolderFailed += OnOpenFolderFailed;
        }


        /// <summary>
        /// SubWindow に貼り付けられたときに、フォルダー選択ダイアログ用のウィンドウハンドルを ViewModel に渡す
        /// </summary>
        /// <param name="windowHandle">貼り付け先のウィンドウハンドル</param>
        public void OnAttached(nint windowHandle)
        {
            ViewModel.WindowHandle = windowHandle;
        }


        /// <summary>
        /// 「差分削除」ボタンが押されたときに、最新の状態で数え直してから確認し、移動を実行する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private async void OnDeleteDiffClick(object sender, RoutedEventArgs e)
        {
            // プレビューを表示した後にファイルが増減している場合があるため、実行直前の状態で数え直す
            await ViewModel.RefreshAsync();
            if (!ViewModel.CanDeleteDiff)
            {
                return;
            }

            // 移動前に件数と移動先を確認する (誤操作を防ぐため、既定のボタンはキャンセルにする)
            ContentDialog dialog = new()
            {
                Title = DiffDeleteTitle,
                Content = ViewModel.ConfirmMessage,
                PrimaryButtonText = MoveButtonLabel,
                CloseButtonText = CancelButtonLabel,
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot,
                RequestedTheme = DialogThemeHelper.GetTheme(XamlRoot),
            };

            ContentDialogResult result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary)
            {
                return;
            }

            await ViewModel.DeleteDiffAsync();
        }


        /// <summary>
        /// 「閉じる」ボタンが押されたときに、ウィンドウを閉じるよう依頼する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }


        /// <summary>
        /// フォルダーをエクスプローラーで開けなかったときに、ダイアログで知らせる
        /// </summary>
        private async void OnOpenFolderFailed()
        {
            ContentDialog dialog = new()
            {
                Title = OpenInExplorerTitle,
                Content = OpenFolderFailedText,
                CloseButtonText = CloseButtonLabel,
                XamlRoot = XamlRoot,
                RequestedTheme = DialogThemeHelper.GetTheme(XamlRoot),
            };

            await dialog.ShowAsync();
        }
    }
}
