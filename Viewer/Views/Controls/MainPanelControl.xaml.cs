/// <summary>
/// - MainPanelControl.xaml.cs
/// - MainPanelControlのコードビハインド
/// </summary>

using System.ComponentModel;
using Windows.Foundation;

using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using Viewer.Enums;

using Viewer.ViewModels;

using static Viewer.Constants.ZoomConstants;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// メインウィンドウの画像表示部の UserControl
    /// 画像の拡大・縮小と、拡大中のドラッグでの移動を受け持つ (倍率・スクロール位置は画面だけの状態)
    /// </summary>
    public sealed partial class MainPanelControl : UserControl
    {
        /// <summary>
        /// XAML の x:Bind から参照する ViewModel (MainWindow の ViewModel を共有する)
        /// </summary>
        public MainWindowViewModel ViewModel { get; private set; } = null!;

        /// <summary>
        /// ドラッグで画像を移動中か
        /// </summary>
        private bool _isPanning = false;

        /// <summary>
        /// ドラッグを始めたときのポインターの位置 (表示領域の座標)
        /// </summary>
        private Point _panStartPoint;

        /// <summary>
        /// ドラッグを始めたときの横方向のスクロール位置
        /// </summary>
        private double _panStartHorizontalOffset;

        /// <summary>
        /// ドラッグを始めたときの縦方向のスクロール位置
        /// </summary>
        private double _panStartVerticalOffset;


        /// <summary>
        /// コンストラクタ
        /// 拡大表示の範囲と、画像の周りの余白を設定する
        /// </summary>
        public MainPanelControl()
        {
            InitializeComponent();

            ImageScrollViewer.MinZoomFactor = MinZoomFactor;
            ImageScrollViewer.MaxZoomFactor = MaxZoomFactor;
            ImageHost.Padding = new Thickness(ImageMargin);
        }


        /// <summary>
        /// ViewModel を設定し、画像の切り替えと拡大・縮小の依頼を受け取るようにする
        /// x:Bind は画面の読み込み時に値を取得するため、MainWindow を表示する前に呼ぶ
        /// </summary>
        /// <param name="viewModel">MainWindow の ViewModel</param>
        public void Initialize(MainWindowViewModel viewModel)
        {
            ViewModel = viewModel;
            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
            ViewModel.ZoomRequested += OnZoomRequested;
            UpdateZoomMode();
        }


        /// <summary>
        /// 画像表示部にフォーカスを移す (番号の入力を終えたときなど)
        /// 画像表示部は矢印キーを使わないため、MainWindow のキー入力で画像を切り替えられる
        /// </summary>
        public void FocusImage()
        {
            Focus(FocusState.Programmatic);
        }


        /// <summary>
        /// 表示中の画像が切り替わったときに、倍率をウィンドウに合わせた大きさへ戻す
        /// 画像が無くなったときは、拡大・縮小できないようにする
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">変更されたプロパティの情報</param>
        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.ImageSource))
            {
                ResetZoom();
                UpdateZoomMode();
            }
        }


        /// <summary>
        /// 画像を表示しているときだけ、ScrollViewer 標準の拡大・縮小 (ピンチ・Ctrl+ホイール) を使えるようにする
        /// </summary>
        private void UpdateZoomMode()
        {
            ImageScrollViewer.ZoomMode = HasImage() ? ZoomMode.Enabled : ZoomMode.Disabled;
        }


        /// <summary>
        /// 画像を表示しているかを返す (フォルダー未選択・画像の読み込み失敗のときは表示していない)
        /// </summary>
        /// <returns>画像を表示していれば true</returns>
        private bool HasImage()
        {
            return ViewModel.ImageSource is not null;
        }


        /// <summary>
        /// メニュー・フッター・キー操作から拡大・縮小を依頼されたときに、その操作を行う
        /// </summary>
        /// <param name="action">行う操作</param>
        private void OnZoomRequested(ZoomAction action)
        {
            // 画像が無いときは、拡大・縮小しても何も見えないため、ウィンドウに合わせた大きさのままにする
            if (!HasImage() && action != ZoomAction.Reset)
            {
                return;
            }

            switch (action)
            {
                case ZoomAction.ZoomIn:
                    ZoomBy(ZoomStep);
                    break;

                case ZoomAction.ZoomOut:
                    ZoomBy(1 / ZoomStep);
                    break;

                case ZoomAction.Reset:
                    ResetZoom();
                    break;

                case ZoomAction.ActualSize:
                    ZoomToActualSize();
                    break;
            }
        }


        /// <summary>
        /// 画像の1ピクセルを画面の1ピクセルで表示する倍率にする (表示領域の中央を中心にする)
        /// ウィンドウに合わせた大きさより小さくなる画像はウィンドウに合わせた大きさ、
        /// 最大の倍率を超える画像は最大の倍率にする
        /// </summary>
        private void ZoomToActualSize()
        {
            if (ViewModel.ImageSource is not { PixelWidth: > 0 } bitmap
                || DisplayedImage.ActualWidth <= 0
                || XamlRoot is null)
            {
                return;
            }

            // 倍率 1.0 での表示幅 (表示倍率を掛けて物理ピクセルにする) に対する、画像の幅の比が等倍の倍率になる
            double fittedPixelWidth = DisplayedImage.ActualWidth * XamlRoot.RasterizationScale;
            float factor = (float)(bitmap.PixelWidth / fittedPixelWidth);

            // ZoomAt は現在の倍率を基準に中心を合わせるため、表示領域の中央を中心にする
            Point center = new(ImageScrollViewer.ViewportWidth / 2, ImageScrollViewer.ViewportHeight / 2);
            ZoomAt(factor, center, false);
        }


        /// <summary>
        /// 画像の表示領域の大きさが変わったときに、画像の表示枠を表示領域に合わせる
        /// ScrollViewer の中では Stretch が効かないため、表示枠の大きさを明示して倍率 1.0 でウィンドウに合わせる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">大きさの変更の情報</param>
        private void OnImageAreaSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ImageHost.Width = e.NewSize.Width;
            ImageHost.Height = e.NewSize.Height;
        }


        /// <summary>
        /// マウスホイールを回したときに、ポインターの位置を中心に拡大・縮小する (Ctrl の有無は問わない)
        /// 拡大中の移動はドラッグで行うため、ホイールでのスクロールは行わない
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            // 画像が無いときは拡大・縮小しない (ScrollViewer にも渡さず、表示領域を動かさない)
            if (!HasImage())
            {
                e.Handled = true;
                return;
            }

            PointerPoint point = e.GetCurrentPoint(ImageScrollViewer);

            // 横方向のホイール (チルト) は対象にしない
            if (point.Properties.IsHorizontalMouseWheel)
            {
                return;
            }

            // 1目盛りごとに ZoomStep 倍する (奥に回すと拡大、手前に回すと縮小)
            float notches = point.Properties.MouseWheelDelta / MouseWheelDeltaPerNotch;
            float factor = MathF.Pow(ZoomStep, notches);

            // 続けて回したときに前の倍率を基準にできるよう、アニメーションせずに反映する
            ZoomAt(ImageScrollViewer.ZoomFactor * factor, point.Position, true);
            e.Handled = true;
        }


        /// <summary>
        /// 画像をダブルクリックしたときに、拡大中なら元に戻し、そうでなければクリックした位置を中心に拡大する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ダブルクリックのイベント引数</param>
        private void OnImageDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            // 画像が無いときは拡大しない
            if (!HasImage())
            {
                return;
            }

            if (IsZoomed())
            {
                ResetZoom();
            }
            else
            {
                ZoomAt(DoubleTapZoomFactor, e.GetPosition(ImageScrollViewer), false);
            }

            e.Handled = true;
        }


        /// <summary>
        /// 拡大中にマウスの左ボタンを押したときに、ドラッグでの移動を始める
        /// タッチ操作は ScrollViewer 標準のスクロールに任せる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerPressed(object sender, PointerRoutedEventArgs e)
        {
            // 番号入力欄・ファイル名一覧からフォーカスを外し、矢印キーで画像を切り替えられるようにする
            Focus(FocusState.Pointer);

            PointerPoint point = e.GetCurrentPoint(ImageScrollViewer);
            if (!IsZoomed()
                || e.Pointer.PointerDeviceType != PointerDeviceType.Mouse
                || !point.Properties.IsLeftButtonPressed)
            {
                return;
            }

            _isPanning = ImageHost.CapturePointer(e.Pointer);
            _panStartPoint = point.Position;
            _panStartHorizontalOffset = ImageScrollViewer.HorizontalOffset;
            _panStartVerticalOffset = ImageScrollViewer.VerticalOffset;
        }


        /// <summary>
        /// ドラッグ中にポインターが動いたときに、動いた分だけ画像を移動する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPanning)
            {
                return;
            }

            // 表示領域の座標で比べるため、スクロールしてもドラッグ量がずれない
            Point current = e.GetCurrentPoint(ImageScrollViewer).Position;
            ImageScrollViewer.ChangeView(
                _panStartHorizontalOffset - (current.X - _panStartPoint.X),
                _panStartVerticalOffset - (current.Y - _panStartPoint.Y),
                null,
                true
            );
            e.Handled = true;
        }


        /// <summary>
        /// マウスのボタンを離したときに、ドラッグでの移動を終える
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerReleased(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPanning)
            {
                return;
            }

            ImageHost.ReleasePointerCapture(e.Pointer);
            _isPanning = false;
        }


        /// <summary>
        /// ポインターのキャプチャーが外れたとき (ウィンドウ外での解放など) に、ドラッグでの移動を終える
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerCaptureLost(object sender, PointerRoutedEventArgs e)
        {
            _isPanning = false;
        }


        /// <summary>
        /// 現在の倍率に指定した倍率を掛けて、表示領域の中央を中心に拡大・縮小する
        /// </summary>
        /// <param name="factor">掛ける倍率 (1 より大きいと拡大、小さいと縮小)</param>
        private void ZoomBy(float factor)
        {
            // 表示領域の中央を中心にする
            // 続けて押したときに、アニメーション途中の倍率ではなく前の倍率を基準にできるよう、
            // ホイールと同じくアニメーションせずに反映する (押した回数どおりの倍率にする)
            Point center = new(ImageScrollViewer.ViewportWidth / 2, ImageScrollViewer.ViewportHeight / 2);
            ZoomAt(ImageScrollViewer.ZoomFactor * factor, center, true);
        }


        /// <summary>
        /// 指定した倍率に変更する (表示領域上の指定した点が、変更後も同じ位置に来るようにスクロールする)
        /// </summary>
        /// <param name="zoomFactor">変更後の倍率 (最小・最大の範囲に収める)</param>
        /// <param name="viewportPoint">中心にする点 (表示領域の座標)</param>
        /// <param name="disableAnimation">アニメーションせずにすぐ反映するか</param>
        private void ZoomAt(float zoomFactor, Point viewportPoint, bool disableAnimation)
        {
            float currentZoom = ImageScrollViewer.ZoomFactor;
            float newZoom = Math.Clamp(zoomFactor, MinZoomFactor, MaxZoomFactor);

            // 中心にする点の、拡大前の画像上の位置を求め、拡大後のスクロール位置を計算する
            double contentX = (ImageScrollViewer.HorizontalOffset + viewportPoint.X) / currentZoom;
            double contentY = (ImageScrollViewer.VerticalOffset + viewportPoint.Y) / currentZoom;
            double horizontalOffset = Math.Max(0, contentX * newZoom - viewportPoint.X);
            double verticalOffset = Math.Max(0, contentY * newZoom - viewportPoint.Y);

            ImageScrollViewer.ChangeView(horizontalOffset, verticalOffset, newZoom, disableAnimation);
        }


        /// <summary>
        /// 倍率をウィンドウに合わせた大きさ (1.0) に戻す
        /// </summary>
        private void ResetZoom()
        {
            _isPanning = false;
            ImageScrollViewer.ChangeView(0, 0, MinZoomFactor, true);
        }


        /// <summary>
        /// 拡大中かどうかを返す
        /// </summary>
        /// <returns>ウィンドウに合わせた大きさより拡大していれば true</returns>
        private bool IsZoomed()
        {
            return ImageScrollViewer.ZoomFactor - MinZoomFactor > ZoomTolerance;
        }
    }
}
