/// <summary>
/// - ComparedImagePane.xaml.cs
/// - ComparedImagePaneのコードビハインド
/// </summary>

using Windows.Foundation;

using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using Viewer.Models;

using static Viewer.Constants.ImageCompareConstants;
using static Viewer.Constants.ZoomConstants;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// 2枚並べて比較する画像1枚分を表示する UserControl
    /// 拡大・縮小とドラッグでの移動を受け持ち、表示 (倍率・スクロール位置) が変わったことを ViewChanged で知らせる
    /// 左右の連動は、親の ImageCompareControl が ViewChanged を受けて、もう一方に SetView で反映する
    /// </summary>
    public sealed partial class ComparedImagePane : UserControl
    {
        /// <summary>
        /// 表示する画像の依存関係プロパティ
        /// </summary>
        public static readonly DependencyProperty ItemProperty = DependencyProperty.Register(
            nameof(Item),
            typeof(ComparedImage),
            typeof(ComparedImagePane),
            new PropertyMetadata(null, OnItemChanged)
        );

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
        /// もう一方の画像に合わせて表示を変えている最中か (そのときの変化は ViewChanged で知らせない)
        /// </summary>
        private bool _isApplyingLinkedView = false;

        /// <summary>
        /// もう一方の画像に合わせた回数 (古い反映の後始末で、新しい反映中のフラグを戻さないために使う)
        /// </summary>
        private int _linkedViewVersion = 0;

        /// <summary>
        /// 表示する画像 (読み込む前は null)
        /// </summary>
        public ComparedImage? Item
        {
            get => (ComparedImage?)GetValue(ItemProperty);
            set => SetValue(ItemProperty, value);
        }

        /// <summary>
        /// 画像を読み込めなかったか (エラー表示の表示/非表示)
        /// </summary>
        public bool IsError => Item?.IsError ?? false;

        /// <summary>
        /// 利用者の操作で表示 (倍率・スクロール位置) が変わったことを知らせる
        /// </summary>
        public event EventHandler? ViewChanged;

        /// <summary>
        /// 現在の倍率
        /// </summary>
        public float ZoomFactor => ImageScrollViewer.ZoomFactor;

        /// <summary>
        /// 現在の横方向のスクロール位置
        /// </summary>
        public double HorizontalOffset => ImageScrollViewer.HorizontalOffset;

        /// <summary>
        /// 現在の縦方向のスクロール位置
        /// </summary>
        public double VerticalOffset => ImageScrollViewer.VerticalOffset;


        /// <summary>
        /// コンストラクタ
        /// 拡大表示の範囲と、画像の周りの余白を設定する
        /// </summary>
        public ComparedImagePane()
        {
            InitializeComponent();

            ImageScrollViewer.MinZoomFactor = MinZoomFactor;
            ImageScrollViewer.MaxZoomFactor = MaxZoomFactor;
            ImageHost.Padding = new Thickness(ImageMargin);
        }


        /// <summary>
        /// もう一方の画像の表示に合わせて、倍率とスクロール位置を変える (ViewChanged では知らせない)
        /// 既に同じ表示の場合は何もしない (左右で知らせ合って止まらなくなるのを防ぐ)
        /// </summary>
        /// <param name="horizontalOffset">横方向のスクロール位置</param>
        /// <param name="verticalOffset">縦方向のスクロール位置</param>
        /// <param name="zoomFactor">倍率</param>
        public void SetView(double horizontalOffset, double verticalOffset, float zoomFactor)
        {
            if (Math.Abs(ImageScrollViewer.ZoomFactor - zoomFactor) <= ZoomTolerance
                && Math.Abs(ImageScrollViewer.HorizontalOffset - horizontalOffset) <= OffsetTolerance
                && Math.Abs(ImageScrollViewer.VerticalOffset - verticalOffset) <= OffsetTolerance)
            {
                return;
            }

            _isApplyingLinkedView = true;
            int version = ++_linkedViewVersion;
            ImageScrollViewer.ChangeView(horizontalOffset, verticalOffset, zoomFactor, true);

            // スクロール位置が範囲に収められて表示が変わらなかった場合は ViewChanged が来ないため、
            // 反映の処理が終わった後に必ずフラグを戻す (戻さないと、次の利用者の操作が1回分もう一方へ伝わらない)
            // 後から別の SetView を呼んだ場合は、その分のフラグを戻さないよう番号で確かめる
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                if (version == _linkedViewVersion)
                {
                    _isApplyingLinkedView = false;
                }
            });
        }


        /// <summary>
        /// 倍率を枠に合わせた大きさ (1.0) に戻す
        /// </summary>
        public void ResetZoom()
        {
            _isPanning = false;
            ImageScrollViewer.ChangeView(0, 0, MinZoomFactor, true);
        }


        /// <summary>
        /// 表示する画像が変わったときに、エラー表示を更新して倍率を戻す
        /// </summary>
        /// <param name="d">変わった UserControl</param>
        /// <param name="e">変更の情報</param>
        private static void OnItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComparedImagePane pane)
            {
                pane.Bindings.Update();
                pane.ResetZoom();
            }
        }


        /// <summary>
        /// 表示 (倍率・スクロール位置) が変わったときに、利用者の操作によるものであれば知らせる
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">表示の変更の情報</param>
        private void OnImageViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
        {
            if (_isApplyingLinkedView)
            {
                // もう一方に合わせた変更が終わったら、次からは利用者の操作として扱う
                if (!e.IsIntermediate)
                {
                    _isApplyingLinkedView = false;
                }

                return;
            }

            ViewChanged?.Invoke(this, EventArgs.Empty);
        }


        /// <summary>
        /// 画像の表示領域の大きさが変わったときに、画像の表示枠を表示領域に合わせる
        /// ScrollViewer の中では Stretch が効かないため、表示枠の大きさを明示して倍率 1.0 で枠に合わせる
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
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            PointerPoint point = e.GetCurrentPoint(ImageScrollViewer);

            // 横方向のホイール (チルト) は対象にしない
            if (point.Properties.IsHorizontalMouseWheel)
            {
                return;
            }

            // 1目盛りごとに ZoomStep 倍する (奥に回すと拡大、手前に回すと縮小)
            float notches = point.Properties.MouseWheelDelta / MouseWheelDeltaPerNotch;
            float factor = MathF.Pow(ZoomStep, notches);
            ZoomAt(ImageScrollViewer.ZoomFactor * factor, point.Position);
            e.Handled = true;
        }


        /// <summary>
        /// 画像をダブルクリックしたときに、拡大中なら元に戻し、そうでなければクリックした位置を中心に拡大する
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ダブルクリックのイベント引数</param>
        private void OnImageDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (ImageScrollViewer.ZoomFactor - MinZoomFactor > ZoomTolerance)
            {
                ResetZoom();
            }
            else
            {
                ZoomAt(DoubleTapZoomFactor, e.GetPosition(ImageScrollViewer));
            }

            e.Handled = true;
        }


        /// <summary>
        /// 拡大中にマウスの左ボタンを押したときに、ドラッグでの移動を始める
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerPressed(object sender, PointerRoutedEventArgs e)
        {
            PointerPoint point = e.GetCurrentPoint(ImageScrollViewer);
            if (ImageScrollViewer.ZoomFactor - MinZoomFactor <= ZoomTolerance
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
        /// ポインターのキャプチャーが外れたときに、ドラッグでの移動を終える
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">ポインターのイベント引数</param>
        private void OnImagePointerCaptureLost(object sender, PointerRoutedEventArgs e)
        {
            _isPanning = false;
        }


        /// <summary>
        /// 指定した倍率に変更する (表示領域上の指定した点が、変更後も同じ位置に来るようにスクロールする)
        /// 左右を連動させるときに途中の表示がずれないよう、アニメーションせずにすぐ反映する
        /// </summary>
        /// <param name="zoomFactor">変更後の倍率 (最小・最大の範囲に収める)</param>
        /// <param name="viewportPoint">中心にする点 (表示領域の座標)</param>
        private void ZoomAt(float zoomFactor, Point viewportPoint)
        {
            float currentZoom = ImageScrollViewer.ZoomFactor;
            float newZoom = Math.Clamp(zoomFactor, MinZoomFactor, MaxZoomFactor);

            double contentX = (ImageScrollViewer.HorizontalOffset + viewportPoint.X) / currentZoom;
            double contentY = (ImageScrollViewer.VerticalOffset + viewportPoint.Y) / currentZoom;
            double horizontalOffset = Math.Max(0, contentX * newZoom - viewportPoint.X);
            double verticalOffset = Math.Max(0, contentY * newZoom - viewportPoint.Y);

            ImageScrollViewer.ChangeView(horizontalOffset, verticalOffset, newZoom, true);
        }
    }
}
