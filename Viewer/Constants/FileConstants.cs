/// <summary>
/// - FileConstants.cs
/// - ファイル・フォルダー・ファイルサイズに関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// ファイル・フォルダー・ファイルサイズに関する定数
    /// </summary>
    public static class FileConstants
    {
        /// <summary>
        /// ビューアーで表示対象とする画像の拡張子
        /// </summary>
        public static readonly string[] ImageExtensions =
        [
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".tif", ".webp", ".heic", ".heif"
        ];

        /// <summary>
        /// JPG の拡張子
        /// </summary>
        public const string JpgExtension = ".jpg";

        /// <summary>
        /// JPEG の拡張子
        /// </summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>
        /// 比較・リネームで対象とする RAW データの拡張子
        /// </summary>
        public static readonly string[] RawExtensions =
        [
            // 汎用・標準規格
            ".dng",

            // Canon
            ".cr2", ".cr3",

            // Nikon
            ".nef", ".nrw",

            // Sony
            ".arw", ".sr2", ".srf",

            // Fujifilm
            ".raf",

            // OM SYSTEM / Olympus
            ".orf",

            // Panasonic
            ".rw2",

            // 汎用 (一部機種・変換データなど)
            ".raw",
        ];

        /// <summary>
        /// 差分の RAW データを移動する先のフォルダー名
        /// </summary>
        public const string DeleteFolderName = "delete";

        /// <summary>
        /// フォルダー選択ダイアログで、すべての種類を許可するフィルター
        /// </summary>
        public const string FolderPickerFilterAll = "*";

        /// <summary>
        /// 画像が未選択であることを表すインデックス
        /// </summary>
        public const int NoSelectionIndex = -1;

        /// <summary>
        /// フォルダー読み込み時に、先頭の画像を表示するため最初に取得するファイル数
        /// </summary>
        public const uint FirstBatchSize = 1;

        /// <summary>
        /// フォルダー読み込み時に、残りのファイルを取得する1回あたりの件数
        /// </summary>
        public const uint LoadBatchSize = 200;

        /// <summary>
        /// 1 KB のバイト数
        /// </summary>
        public const ulong BytesPerKb = 1024;

        /// <summary>
        /// 1 MB のバイト数
        /// </summary>
        public const ulong BytesPerMb = BytesPerKb * 1024;

        /// <summary>
        /// ファイルサイズ (KB / MB) の表示書式
        /// </summary>
        public const string FileSizeFormat = "0.0";

        /// <summary>
        /// ファイルサイズの単位 (バイト)
        /// </summary>
        public const string SizeUnitByte = "B";

        /// <summary>
        /// ファイルサイズの単位 (キロバイト)
        /// </summary>
        public const string SizeUnitKb = "KB";

        /// <summary>
        /// ファイルサイズの単位 (メガバイト)
        /// </summary>
        public const string SizeUnitMb = "MB";
    }
}
