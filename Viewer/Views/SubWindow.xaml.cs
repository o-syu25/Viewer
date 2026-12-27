/// <summary>
/// - SubWindow.xaml.cs
/// - SubWindowのコードビハインド
/// </summary>

using System.Runtime.InteropServices;
using Windows.System;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using static Viewer.Constants.UiConstants;


namespace Viewer.Views
{
    /// <summary>
    /// UserControl を貼り付けて表示する汎用のサブウィンドウ
    /// タイトル・アイコン・サイズの設定と、貼り付けた UserControl からの閉じる依頼を受け持つ
    /// </summary>
    public sealed partial class SubWindow : Window
    {
        /// <summary>
        /// 貼り付けた UserControl
        /// </summary>
        private readonly UserControl _content;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="content">貼り付ける UserControl</param>
        /// <param name="title">ウィンドウのタイトル</param>
        /// <param name="width">ウィンドウの幅 (表示倍率 100% のときのピクセル数)</param>
        /// <param name="height">ウィンドウの高さ (表示倍率 100% のときのピクセル数)</param>
        public SubWindow(UserControl content, string title, int width, int height)
        {
            InitializeComponent();

            _content = content;
            Title = title;
            ContentHost.Content = content;

            // ウィンドウアイコンを設定する
            AppWindow.SetIcon(AppIconPath);

            // AppWindow.Resize は物理ピクセルで指定するため、表示倍率に合わせて拡大する
            nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(this);
            double scale = GetDpiForWindow(windowHandle) / BaseDpi;
            AppWindow.Resize(new Windows.Graphics.SizeInt32(
                (int)(width * scale),
                (int)(height * scale)
            ));

            // 貼り付けた UserControl にウィンドウハンドルを渡し、閉じる依頼を受け取る
            if (content is ISubWindowContent subWindowContent)
            {
                subWindowContent.OnAttached(windowHandle);
                subWindowContent.CloseRequested += OnCloseRequested;
            }

            // Esc でウィンドウを閉じる
            content.KeyDown += OnContentKeyDown;

            Closed += OnClosed;
        }


        /// <summary>
        /// ウィンドウを最大化する (表示する前に呼ぶと、最大化した状態で表示される)
        /// 最大化を解除したときは、コンストラクタで指定した大きさに戻る
        /// </summary>
        public void Maximize()
        {
            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.Maximize();
            }
        }


        /// <summary>
        /// 最大化・最小化していないときのウィンドウの大きさを、表示倍率 100% のときのピクセル数で取得する
        /// (閉じるときに大きさを保存し、次に開くときに同じ大きさで開くために使う)
        /// </summary>
        /// <returns>ウィンドウの幅と高さ (最大化・最小化している場合は null)</returns>
        public (int Width, int Height)? GetRestoredSize()
        {
            if (AppWindow.Presenter is OverlappedPresenter presenter
                && presenter.State != OverlappedPresenterState.Restored)
            {
                return null;
            }

            nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(this);
            double scale = GetDpiForWindow(windowHandle) / BaseDpi;
            return (
                (int)Math.Round(AppWindow.Size.Width / scale),
                (int)Math.Round(AppWindow.Size.Height / scale)
            );
        }


        /// <summary>
        /// ウィンドウの DPI を取得する (表示倍率 100% で 96)
        /// </summary>
        /// <param name="hwnd">ウィンドウハンドル</param>
        /// <returns>ウィンドウの DPI</returns>
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(nint hwnd);


        /// <summary>
        /// 貼り付けた UserControl から閉じる依頼があったときに、ウィンドウを閉じる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">イベント引数</param>
        private void OnCloseRequested(object? sender, EventArgs e)
        {
            Close();
        }


        /// <summary>
        /// ウィンドウが閉じられたときに、貼り付けた UserControl のイベントの購読を解除する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnClosed(object sender, WindowEventArgs args)
        {
            if (_content is ISubWindowContent subWindowContent)
            {
                subWindowContent.CloseRequested -= OnCloseRequested;
            }

            _content.KeyDown -= OnContentKeyDown;
        }


        /// <summary>
        /// Esc が押されたときに、ウィンドウを閉じる
        /// ダイアログ・ドロップダウンなどが先に Esc を使った場合 (処理済みの場合) は閉じない
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">キー入力のイベント引数</param>
        private void OnContentKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key != VirtualKey.Escape || e.Handled)
            {
                return;
            }

            e.Handled = true;
            Close();
        }
    }
}
