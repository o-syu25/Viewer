/// <summary>
/// - Converters.cs
/// - XAML の x:Bind 関数構文で使う変換ヘルパー
/// </summary>

using Microsoft.UI.Xaml;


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
    }
}
