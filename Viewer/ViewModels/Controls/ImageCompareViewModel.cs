/// <summary>
/// - ImageCompareViewModel.cs
/// - ImageCompareControlのViewModel
/// </summary>

using CommunityToolkit.Mvvm.ComponentModel;

using Viewer.Models;

using static Viewer.Constants.ImageCompareConstants;


namespace Viewer.ViewModels.Controls
{
    /// <summary>
    /// 2枚並べて比較する画面 (ImageCompareControl) のViewModel
    /// 現時点では画面確認用のダミーデータ (アプリのロゴ画像) を表示する
    /// </summary>
    public partial class ImageCompareViewModel : ObservableObject
    {
        /// <summary>
        /// 左に表示する画像
        /// </summary>
        [ObservableProperty]
        public partial ComparedImage LeftImage { get; set; } = new(
            new Uri(DummyLeftImageUri),
            "Square150x150Logo.scale-200.png",
            @"C:\Pictures\Sample\Square150x150Logo.scale-200.png",
            "300 × 300 px  /  12.3 KB  /  2026/01/01 12:00:00"
        );

        /// <summary>
        /// 右に表示する画像
        /// </summary>
        [ObservableProperty]
        public partial ComparedImage RightImage { get; set; } = new(
            new Uri(DummyRightImageUri),
            "Wide310x150Logo.scale-200.png",
            @"C:\Pictures\Sample\Wide310x150Logo.scale-200.png",
            "620 × 300 px  /  18.7 KB  /  2026/01/01 12:00:05"
        );

        /// <summary>
        /// 画面確認用のダミーであることを示す案内
        /// </summary>
        public string NoticeText { get; } = DummyNoticeText;
    }
}
