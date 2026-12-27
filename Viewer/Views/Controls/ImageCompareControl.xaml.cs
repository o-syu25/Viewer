/// <summary>
/// - ImageCompareControl.xaml.cs
/// - ImageCompareControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Viewer.Helpers;

using Viewer.Models;

using Viewer.ViewModels.Controls;

using static Viewer.Constants.FileConstants;
using static Viewer.Constants.ImageCompareConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// 2枚の画像を横に並べて比較する UserControl
    /// SubWindow に貼り付けて、メインウィンドウとは別のウィンドウとして表示する
    /// 連動がオンの間は、片方の拡大・縮小とスクロールを、もう一方にも同じ倍率・位置で反映する
    /// </summary>
    public sealed partial class ImageCompareControl : UserControl, ISubWindowContent
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel
        /// </summary>
        public ImageCompareViewModel ViewModel { get; } = new();

        /// <summary>
        /// ウィンドウを閉じるよう SubWindow に依頼する
        /// </summary>
        public event EventHandler? CloseRequested;

        /// <summary>
        /// 「左を残す」「右を残す」で、残さない方の画像を delete フォルダーへ移動するよう頼む (移動する画像のパス)
        /// </summary>
        public event Action<string>? DeleteRequested;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        public ImageCompareControl()
        {
            InitializeComponent();
        }


        /// <summary>
        /// SubWindow に貼り付けられたときに呼ばれる (この画面ではウィンドウハンドルを使わない)
        /// </summary>
        /// <param name="windowHandle">貼り付け先のウィンドウハンドル</param>
        public void OnAttached(nint windowHandle)
        {
        }


        /// <summary>
        /// 片方の画像の表示 (倍率・スクロール位置) が変わったときに、連動がオンであればもう一方にも反映する
        /// 左右の表示枠は同じ大きさなので、同じ倍率・スクロール位置にすると同じ部分を見比べられる
        /// </summary>
        /// <param name="sender">表示が変わった画像</param>
        /// <param name="e">イベント引数</param>
        private void OnPaneViewChanged(object? sender, EventArgs e)
        {
            if (!ViewModel.IsViewLinked || sender is not ComparedImagePane source)
            {
                return;
            }

            ComparedImagePane target = source == LeftPane ? RightPane : LeftPane;
            target.SetView(source.HorizontalOffset, source.VerticalOffset, source.ZoomFactor);
        }


        /// <summary>
        /// 「枠に合わせる」が押されたときに、左右の倍率を元に戻す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnResetZoomClick(object sender, RoutedEventArgs e)
        {
            LeftPane.ResetZoom();
            RightPane.ResetZoom();
        }


        /// <summary>
        /// 「左を残す」が押されたときに、確認してから右の画像を delete フォルダーへ移動する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private async void OnKeepLeftClick(object sender, RoutedEventArgs e)
        {
            await KeepAsync(ViewModel.LeftImage, ViewModel.RightImage);
        }


        /// <summary>
        /// 「右を残す」が押されたときに、確認してから左の画像を delete フォルダーへ移動する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private async void OnKeepRightClick(object sender, RoutedEventArgs e)
        {
            await KeepAsync(ViewModel.RightImage, ViewModel.LeftImage);
        }


        /// <summary>
        /// 残す画像と移動する画像を確認し、移動をメインウィンドウに頼んでからウィンドウを閉じる
        /// (移動はメインウィンドウの Delete と同じ処理で行い、元に戻すの記録も残す。失敗はメインウィンドウで知らせる)
        /// </summary>
        /// <param name="kept">残す画像</param>
        /// <param name="removed">delete フォルダーへ移動する画像</param>
        private async Task KeepAsync(ComparedImage? kept, ComparedImage? removed)
        {
            if (kept is null || removed is null)
            {
                return;
            }

            // 誤操作を防ぐため、残す画像・移動する画像と移動先を確認する (既定のボタンはキャンセル)
            string deleteFolder = Path.Combine(Path.GetDirectoryName(removed.Path) ?? string.Empty, DeleteFolderName);
            ContentDialog dialog = new()
            {
                Title = KeepImageTitle,
                Content = string.Format(
                    KeepImageConfirmFormat,
                    Path.GetFileName(kept.Path),
                    Path.GetFileName(removed.Path),
                    deleteFolder
                ),
                PrimaryButtonText = DeleteConfirmButtonLabel,
                CloseButtonText = CancelButtonLabel,
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot,
                RequestedTheme = DialogThemeHelper.GetTheme(XamlRoot),
            };

            ContentDialogResult result;
            try
            {
                result = await dialog.ShowAsync();
            }
            catch (Exception)
            {
                // 別のダイアログを表示中の場合は、同時に開けないため何もしない
                return;
            }

            // 確認している間に別の2枚に入れ替わった場合は、確認した画像と違うため移動しない
            if (result != ContentDialogResult.Primary
                || ViewModel.LeftImage is null
                || ViewModel.RightImage is null
                || (removed != ViewModel.LeftImage && removed != ViewModel.RightImage))
            {
                return;
            }

            DeleteRequested?.Invoke(removed.Path);
            CloseRequested?.Invoke(this, EventArgs.Empty);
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
    }
}
