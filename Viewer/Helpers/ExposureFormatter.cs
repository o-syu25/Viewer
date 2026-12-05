/// <summary>
/// - ExposureFormatter.cs
/// - 露光時間 (シャッタースピード) を表示用の文字列に変換する
/// </summary>

using System.Globalization;

using static Viewer.Constants.MetadataConstants;


namespace Viewer.Helpers
{
    /// <summary>
    /// 露光時間 (シャッタースピード) を表示用の文字列に変換する
    /// フッターのメタデータ表示と CSV 出力で共通に使う
    /// </summary>
    public static class ExposureFormatter
    {
        /// <summary>
        /// 露光時間を「1/250 s」「2.5 s」の形にする (1秒未満は 1/N s の形)
        /// 単位の「s」を付けるのは、CSV を Excel で開いたときに「1/30」などが日付として読み込まれないようにするため
        /// </summary>
        /// <param name="exposureTime">露光時間 (s 0 より大きい値)</param>
        /// <returns>表示用の文字列</returns>
        public static string Format(double exposureTime)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            if (exposureTime < 1)
            {
                return string.Format(ExposureFractionFormat, Math.Round(1 / exposureTime).ToString(culture));
            }

            return string.Format(ExposureSecondsTextFormat, exposureTime.ToString(DecimalFormat, culture));
        }
    }
}
