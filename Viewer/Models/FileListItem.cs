namespace Viewer.Models;

/// <summary>
/// 左ペインのファイルリストに表示する項目 (UI確認用のダミーモデル)。
/// 実装進行に合わせて実データ (StorageFile 等) に差し替える。
/// </summary>
public class FileListItem
{
    public string FileName { get; set; } = string.Empty;
    public string FileSize { get; set; } = string.Empty;
}
