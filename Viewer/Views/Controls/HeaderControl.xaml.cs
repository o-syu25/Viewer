/// <summary>
/// - HeaderControl.xaml.cs
/// - HeaderControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml.Controls;

using Viewer.ViewModels;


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
    }
}
