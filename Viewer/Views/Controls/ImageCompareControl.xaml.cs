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
