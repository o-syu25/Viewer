/// <summary>
/// - SettingsControl.xaml.cs
/// - SettingsControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Viewer.Services;

using Viewer.ViewModels.Controls;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// 設定画面の UserControl
    /// SubWindow に貼り付けて、メインウィンドウとは別のウィンドウとして表示する
    /// </summary>
    public sealed partial class SettingsControl : UserControl, ISubWindowContent
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel
        /// </summary>
        public SettingsViewModel ViewModel { get; }

        /// <summary>
        /// ウィンドウを閉じるよう SubWindow に依頼する
        /// </summary>
        public event EventHandler? CloseRequested;


        /// <summary>
        /// コンストラクタ
        /// x:Bind は画面の読み込み時に値を取得するため、ViewModel は InitializeComponent の前に作る
        /// </summary>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス</param>
        /// <param name="themeService">テーマの切り替えを行うサービス</param>
        public SettingsControl(ISettingsService settingsService, IThemeService themeService)
        {
            ViewModel = new SettingsViewModel(settingsService, themeService);
            InitializeComponent();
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
