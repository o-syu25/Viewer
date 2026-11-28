/// <summary>
/// - RenameWindow.xaml.cs
/// - RenameWindowのコードビハインド
/// </summary>

using Microsoft.UI.Xaml;

using Viewer.ViewModels;

using static Viewer.Constants.RenameConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.Views
{
    /// <summary>
    /// ファイル名の一括変更を行うウィンドウ
    /// メインウィンドウとは別のウィンドウとして開く
    /// </summary>
    public sealed partial class RenameWindow : Window
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel
        /// </summary>
        public RenameViewModel ViewModel { get; }


        /// <summary>
        /// コンストラクタ
        /// ウィンドウのアイコンとサイズを設定する
        /// </summary>
        public RenameWindow()
        {
            // フォルダー選択ダイアログの表示にウィンドウハンドルが必要なため、画面の生成より先に ViewModel を作る
            ViewModel = new RenameViewModel(WinRT.Interop.WindowNative.GetWindowHandle(this));

            InitializeComponent();

            // ウィンドウアイコンとサイズを設定する
            AppWindow.SetIcon(AppIconPath);
            AppWindow.Resize(new Windows.Graphics.SizeInt32(RenameWindowWidth, RenameWindowHeight));
        }


        /// <summary>
        /// 「閉じる」ボタンが押されたときにウィンドウを閉じる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
