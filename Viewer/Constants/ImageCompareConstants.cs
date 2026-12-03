/// <summary>
/// - ImageCompareConstants.cs
/// - 2枚並べて比較するウィンドウに関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// 2枚並べて比較するウィンドウに関する定数
    /// </summary>
    public static class ImageCompareConstants
    {
        /// <summary>
        /// 2枚並べて比較するウィンドウのタイトル
        /// </summary>
        public const string ImageCompareWindowTitle = "2枚並べて比較";

        /// <summary>
        /// 最大化を解除したときのウィンドウの幅 (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int ImageCompareWindowWidth = 1280;

        /// <summary>
        /// 最大化を解除したときのウィンドウの高さ (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int ImageCompareWindowHeight = 800;

        /// <summary>
        /// 画面確認用のダミー画像 (左)
        /// </summary>
        public const string DummyLeftImageUri = "ms-appx:///Assets/Square150x150Logo.scale-200.png";

        /// <summary>
        /// 画面確認用のダミー画像 (右)
        /// </summary>
        public const string DummyRightImageUri = "ms-appx:///Assets/Wide310x150Logo.scale-200.png";

        /// <summary>
        /// 画面確認用のダミーであることを示す案内
        /// </summary>
        public const string DummyNoticeText = "画面確認用のダミー表示です。チェックした2枚の画像の表示は、次の段階で実装します。";
    }
}
