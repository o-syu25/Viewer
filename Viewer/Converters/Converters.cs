/// <summary>
/// - Converters.cs
/// - XAML の x:Bind 関数構文で使う変換ヘルパー
/// </summary>

using Microsoft.UI.Xaml;

using static Viewer.Constants.UiConstants;


namespace Viewer.Converters
{
    /// <summary>
    /// XAML の x:Bind 関数構文で使う変換ヘルパー
    /// </summary>
    public static class Converters
    {
        /// <summary>
        /// bool を Visibility に変換する (true: 表示 / false: 折りたたみ)
        /// </summary>
        /// <param name="value">表示するかどうか</param>
        /// <returns>対応する Visibility</returns>
        public static Visibility BoolToVisibility(bool value) =>
            value ? Visibility.Visible : Visibility.Collapsed;


        /// <summary>
        /// bool を不透明度に変換する (true: 不透明 / false: 透明)
        /// 不透明度の変化にトランジションを付けると、フェードで表示/非表示を切り替えられる
        /// </summary>
        /// <param name="value">表示するかどうか</param>
        /// <returns>対応する不透明度</returns>
        public static double BoolToOpacity(bool value) =>
            value ? VisibleOpacity : HiddenOpacity;
    }
}
