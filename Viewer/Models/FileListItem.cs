/// <summary>
/// - FileListItem.cs
/// - 画像ファイル1件分の情報を保持するモデル
/// </summary>

using Windows.Storage;

using Microsoft.UI.Xaml.Media.Imaging;

namespace Viewer.Models
{
    /// <summary>
    /// 画像ファイル1件分の情報を保持するモデル
    /// StorageFile を保持し、サムネイル・ファイル名・サイズを公開する
    /// </summary>
    public class FileListItem
    {
        /// <summary>
        /// 対象の画像ファイル
        /// </summary>
        public StorageFile File { get; }

        /// <summary>
        /// ファイル名 (拡張子付き)
        /// </summary>
        public string FileName => File.Name;

        /// <summary>
        /// 表示用に整形したファイルサイズ (例: 2.4 MB)
        /// </summary>
        public string FileSize { get; }

        /// <summary>
        /// サムネイル画像 (取得できなかった場合は null)
        /// </summary>
        public BitmapImage? Thumbnail { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="file">対象の画像ファイル</param>
        /// <param name="sizeBytes">ファイルサイズ (バイト)</param>
        /// <param name="thumbnail">サムネイル画像</param>
        public FileListItem(StorageFile file, ulong sizeBytes, BitmapImage? thumbnail)
        {
            File = file;
            FileSize = FormatSize(sizeBytes);
            Thumbnail = thumbnail;
        }


        /// <summary>
        /// バイト数を B / KB / MB の表示用文字列に変換する
        /// </summary>
        /// <param name="bytes">ファイルサイズ (バイト)</param>
        /// <returns>整形後の文字列</returns>
        private static string FormatSize(ulong bytes) => bytes switch
        {
            >= 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.0} MB",
            >= 1024        => $"{bytes / 1024.0:0.0} KB",
            _              => $"{bytes} B",
        };


        /// <summary>
        /// ViewModel など外部から利用するためのサイズ整形メソッド
        /// </summary>
        /// <param name="bytes">ファイルサイズ (バイト)</param>
        /// <returns>整形後の文字列</returns>
        public static string FormatSizePublic(ulong bytes) => FormatSize(bytes);
    }
}
