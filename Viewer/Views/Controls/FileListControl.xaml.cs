/// <summary>
/// - FileListControl.xaml.cs
/// - FileListControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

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


        /// <summary>
        /// 右クリックされたときに、画像の行の上でなければメニューを開かない (一覧の空き領域では開かない)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">右クリックのイベント引数</param>
        private void OnFileListContextRequested(UIElement sender, ContextRequestedEventArgs e)
        {
            if (!IsInsideListItem(e.OriginalSource as DependencyObject))
            {
                e.Handled = true;
            }
        }


        /// <summary>
        /// 要素が、一覧の行 (ListViewItem) の中にあるかを返す
        /// </summary>
        /// <param name="element">確認する要素</param>
        /// <returns>行の中にあれば true</returns>
        private static bool IsInsideListItem(DependencyObject? element)
        {
            DependencyObject? current = element;
            while (current is not null)
            {
                if (current is ListViewItem)
                {
                    return true;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return false;
        }
    }
}
