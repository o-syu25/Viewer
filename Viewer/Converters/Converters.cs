using Microsoft.UI.Xaml;

namespace Viewer.Converters;

/// <summary>
/// XAML の x:Bind 関数構文で使う変換ヘルパー。
/// </summary>
public static class Converters
{
    /// <summary>メタデータ表示部の既定幅</summary>
    public const double MetadataPaneWidth = 300.0;

    /// <summary>ファイルリスト表示部の既定幅</summary>
    public const double FileListPaneWidth = 260.0;

    public static Visibility BoolToVisibility(bool value) =>
        value ? Visibility.Visible : Visibility.Collapsed;

    public static double BoolToMetadataWidth(bool value) =>
        value ? MetadataPaneWidth : 0.0;

    public static double BoolToFileListWidth(bool value) =>
        value ? FileListPaneWidth : 0.0;
}
