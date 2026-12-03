/// <summary>
/// - FileSizeFormatter.cs
/// - ファイルサイズを表示用の文字列に変換する
/// </summary>

using static Viewer.Constants.FileConstants;


namespace Viewer.Helpers
{
    /// <summary>
    /// ファイルサイズを表示用の文字列に変換する (メインウィンドウのメタデータと、2枚並べて比較で共通に使う)
    /// </summary>
    public static class FileSizeFormatter
    {
        /// <summary>
        /// バイト数を B / KB / MB の表示用文字列に変換する
        /// </summary>
        /// <param name="bytes">ファイルサイズ (バイト)</param>
        /// <returns>整形後の文字列</returns>
        public static string Format(ulong bytes) => bytes switch
        {
            >= BytesPerMb => $"{(bytes / (double)BytesPerMb).ToString(FileSizeFormat)} {SizeUnitMb}",
            >= BytesPerKb => $"{(bytes / (double)BytesPerKb).ToString(FileSizeFormat)} {SizeUnitKb}",
            _             => $"{bytes} {SizeUnitByte}",
        };
    }
}
