/// <summary>
/// - FileListControl.xaml.cs
/// - FileListControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml.Controls;

using Viewer.ViewModels;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// メインウィンドウのファイル名一覧 (サイドパネル) の UserControl
    /// 行を選ぶとその画像に移動し、画像を切り替えると表示中の画像の行を選択して見える位置までスクロールする
    /// </summary>
    public sealed partial class FileListControl : UserControl
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel (MainWindow の ViewModel を共有する)
        /// </summary>
        public MainWindowViewModel ViewModel { get; private set; } = null!;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FileListControl()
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
        /// 選択している行が変わったときに、その行が見える位置までスクロールする
        /// (矢印キーなどで画像を切り替えたときも、表示中の画像の行が隠れないようにする)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">選択の変更の情報</param>
        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FileListView.SelectedItem is not null)
            {
                FileListView.ScrollIntoView(FileListView.SelectedItem);
            }
        }
    }
}
