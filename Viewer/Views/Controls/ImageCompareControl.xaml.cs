/// <summary>
/// - ImageCompareControl.xaml.cs
/// - ImageCompareControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Viewer.ViewModels.Controls;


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
