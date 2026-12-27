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
        /// フォルダー内のファイルを列挙するときに、すべてのファイル名に一致させるパターン
        /// </summary>
        public const string AllFilesPattern = "*";

        /// <summary>
        /// 削除・一括削除を元に戻せる回数 (これより古い操作は元に戻せなくなる)
        /// </summary>
        public const int MaxUndoCount = 50;

        /// <summary>
        /// フォルダーの読み込み中に、見つけた画像の件数をフッターへ知らせる間隔 (この件数ごとに知らせる)
        /// </summary>
        public const int FolderLoadProgressInterval = 200;

        /// <summary>
        /// 画像の一覧に含めないファイルの属性 (隠しファイル・システムファイル)
        /// </summary>
        public const FileAttributes SkippedFileAttributes = FileAttributes.Hidden | FileAttributes.System;

        /// <summary>
        /// フォルダーの監視で、連続した変更をまとめて一覧へ反映するまでの待ち時間 (ミリ秒)
        /// </summary>
        public const int FolderWatchDelayMilliseconds = 400;

        /// <summary>
        /// フォルダーの監視で、変更の通知をためておくバッファーの大きさ (バイト)
        /// 既定の 8KB では、多数のファイルを一度に追加・削除したときに取りこぼしやすいため 64KB にする
        /// </summary>
        public const int FolderWatchBufferSize = 64 * 1024;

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
