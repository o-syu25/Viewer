/// <summary>
/// - FileListItem.cs
/// - 左ペインのファイルリストに表示する1項目
/// </summary>

using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;

namespace Viewer.Models;


/// <summary>
/// 左ペインのファイルリストに表示する1項目
/// StorageFile を保持し、サムネイル・ファイル名・サイズを公開する
/// </summary>
public class FileListItem
{
    public StorageFile File { get; }
    public string FileName => File.Name;
    public string FileSize { get; }
    public BitmapImage? Thumbnail { get; }

    public FileListItem(StorageFile file, ulong sizeBytes, BitmapImage? thumbnail)
    {
        File = file;
        FileSize = FormatSize(sizeBytes);
        Thumbnail = thumbnail;
    }

    private static string FormatSize(ulong bytes) => bytes switch
    {
        >= 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.0} MB",
        >= 1024        => $"{bytes / 1024.0:0.0} KB",
        _              => $"{bytes} B",
    };

    public static string FormatSizePublic(ulong bytes) => FormatSize(bytes);
}
