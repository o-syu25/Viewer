/// <summary>
/// - FooterControl.xaml.cs
/// - FooterControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml.Controls;

using Viewer.ViewModels;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// メインウィンドウのフッター (メタデータ・比較先フォルダー・パス・拡大縮小ボタン) の UserControl
    /// </summary>
    public sealed partial class FooterControl : UserControl
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel (MainWindow の ViewModel を共有する)
        /// </summary>
        public MainWindowViewModel ViewModel { get; private set; } = null!;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FooterControl()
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
