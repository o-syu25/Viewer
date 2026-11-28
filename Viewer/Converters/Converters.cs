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
        /// メタデータ表示部の既定幅
        /// </summary>
        public const double MetadataPaneWidth = 300.0;

        /// <summary>
        /// ファイルリスト表示部の既定幅
        /// </summary>
        public const double FileListPaneWidth = 260.0;


        /// <summary>
        /// bool を Visibility に変換する (true: 表示 / false: 折りたたみ)
        /// </summary>
        /// <param name="value">表示するかどうか</param>
        /// <returns>対応する Visibility</returns>
        public static Visibility BoolToVisibility(bool value) =>
            value ? Visibility.Visible : Visibility.Collapsed;


        /// <summary>
        /// メタデータ表示部の幅を返す (true: 既定幅 / false: 0)
        /// </summary>
        /// <param name="value">表示するかどうか</param>
        /// <returns>表示部の幅</returns>
        public static double BoolToMetadataWidth(bool value) =>
            value ? MetadataPaneWidth : 0.0;


        /// <summary>
        /// ファイルリスト表示部の幅を返す (true: 既定幅 / false: 0)
        /// </summary>
        /// <param name="value">表示するかどうか</param>
        /// <returns>表示部の幅</returns>
        public static double BoolToFileListWidth(bool value) =>
            value ? FileListPaneWidth : 0.0;
    }
}
