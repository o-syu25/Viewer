/// <summary>
/// - ZoomConstants.cs
/// - 画像の拡大表示に関する定数
/// </summary>

using Windows.System;


namespace Viewer.Constants
{
    /// <summary>
    /// 画像の拡大表示に関する定数
    /// 倍率 1.0 は「ウィンドウに合わせた大きさ」を表す
    /// </summary>
    public static class ZoomConstants
    {
        /// <summary>
        /// 最小の倍率 (ウィンドウに合わせた大きさ。これより小さくはしない)
        /// </summary>
        public const float MinZoomFactor = 1.0f;

        /// <summary>
        /// 最大の倍率
        /// </summary>
        public const float MaxZoomFactor = 8.0f;

        /// <summary>
        /// キー・メニューで拡大・縮小するときの1回あたりの倍率
        /// </summary>
        public const float ZoomStep = 1.25f;

        /// <summary>
        /// ダブルクリックで拡大するときの倍率
        /// </summary>
        public const float DoubleTapZoomFactor = 2.0f;

        /// <summary>
        /// 拡大中かどうかを判定するときの誤差の許容範囲
        /// </summary>
        public const float ZoomTolerance = 0.01f;

        /// <summary>
        /// 画像の周りの余白
        /// </summary>
        public const double ImageMargin = 16.0;

        /// <summary>
        /// マウスホイール1目盛りあたりの回転量 (WHEEL_DELTA)
        /// </summary>
        public const float MouseWheelDeltaPerNotch = 120.0f;

        /// <summary>
        /// 「+」キー (メインキーボードの ; / + キー。VK_OEM_PLUS)
        /// </summary>
        public const VirtualKey OemPlusKey = (VirtualKey)187;

        /// <summary>
        /// 「-」キー (メインキーボードの - キー。VK_OEM_MINUS)
        /// </summary>
        public const VirtualKey OemMinusKey = (VirtualKey)189;

        /// <summary>
        /// 「,」キー (メインキーボードの , キー。VK_OEM_COMMA。設定を開く Ctrl+, に使う)
        /// </summary>
        public const VirtualKey OemCommaKey = (VirtualKey)188;
    }
}
