/// <summary>
/// - FooterControl.xaml.cs
/// - FooterControlのコードビハインド
/// </summary>

using Windows.System;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using Viewer.ViewModels;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// メインウィンドウのフッター (メタデータ・パス・画像の番号・削除/一括削除ボタン・拡大縮小ボタン) の UserControl
    /// </summary>
    public sealed partial class FooterControl : UserControl
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel (MainWindow の ViewModel を共有する)
        /// </summary>
        public MainWindowViewModel ViewModel { get; private set; } = null!;

        /// <summary>
        /// 番号の入力を終えた (Enter で移動した、または Esc で取り消した) ときに通知する
        /// 矢印キーで続けて画像を切り替えられるよう、MainWindow が画像表示部へフォーカスを戻す
        /// </summary>
        public event EventHandler? NumberInputFinished;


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


        /// <summary>
        /// 番号入力欄にフォーカスを移す (Ctrl+G)
        /// </summary>
        public void FocusNumberInput()
        {
            NumberInput.Focus(FocusState.Keyboard);
        }


        /// <summary>
        /// 番号入力欄にフォーカスが移ったときに、入力済みの番号をすべて選択する (そのまま新しい番号を入力できる)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnNumberInputGotFocus(object sender, RoutedEventArgs e)
        {
            NumberInput.SelectAll();
        }


        /// <summary>
        /// 番号入力欄からフォーカスが外れたときに、確定していない入力を取り消して表示中の番号に戻す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnNumberInputLostFocus(object sender, RoutedEventArgs e)
        {
            ResetNumberInput();
        }


        /// <summary>
        /// 番号入力欄でキーが押されたときに、Enter で入力した番号の画像に移動し、Esc で入力を取り消す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">キー入力のイベント引数</param>
        private void OnNumberInputKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                // 番号の表示は移動の開始時に切り替わるため、画像の読み込みは待たない
                _ = ViewModel.JumpToNumberAsync(NumberInput.Text);
            }
            else if (e.Key != VirtualKey.Escape)
            {
                return;
            }

            // 範囲外・数値以外の入力や、表示中と同じ番号の場合も、表示中の番号に戻す
            ResetNumberInput();
            e.Handled = true;
            NumberInputFinished?.Invoke(this, EventArgs.Empty);
        }


        /// <summary>
        /// 番号入力欄を、表示中の画像の番号に戻す
        /// (番号が変わらない場合は x:Bind による更新が起きないため、ここで明示的に戻す)
        /// </summary>
        private void ResetNumberInput()
        {
            NumberInput.Text = ViewModel.CurrentNumberText;
        }
    }
}
