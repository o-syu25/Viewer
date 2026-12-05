/// <summary>
/// - MetadataCsvWriter.cs
/// - 画像のメタデータを CSV の文字列にする
/// </summary>

using System.Globalization;
using System.Text;

using Viewer.Models;

using static Viewer.Constants.ExportConstants;
using static Viewer.Constants.MetadataConstants;


namespace Viewer.Helpers
{
    /// <summary>
    /// 画像のメタデータを CSV の文字列にする
    /// 表計算で数値として扱えるよう、単位は付けず、取得できなかった項目は空欄にする
    /// 数値・日時は、パソコンの地域の設定によらず同じ書式になるよう、InvariantCulture で書く
    /// </summary>
    public static class MetadataCsvWriter
    {
        /// <summary>
        /// 見出しの行と、画像1枚につき1行を書いた CSV の文字列を作る (改行は CRLF)
        /// </summary>
        /// <param name="rows">出力する画像のメタデータ (この順で書く)</param>
        /// <returns>CSV の文字列</returns>
        public static string Build(IReadOnlyList<ImageMetadata> rows)
        {
            StringBuilder builder = new();
            AppendLine(builder, CsvHeaders);
            foreach (ImageMetadata row in rows)
            {
                AppendLine(builder, CreateFields(row));
            }

            return builder.ToString();
        }


        /// <summary>
        /// 画像1枚分のメタデータを、見出しの順に文字列にする
        /// </summary>
        /// <param name="row">画像のメタデータ</param>
        /// <returns>見出しの順の値</returns>
        private static string[] CreateFields(ImageMetadata row)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            return
            [
                row.Name,
                row.FolderPath,
                row.Width?.ToString(culture) ?? string.Empty,
                row.Height?.ToString(culture) ?? string.Empty,
                row.FileSize?.ToString(culture) ?? string.Empty,
                row.DateTaken?.ToString(DateTakenFormat, culture) ?? string.Empty,
                row.Camera ?? string.Empty,
                row.LensModel ?? string.Empty,
                row.Iso?.ToString(culture) ?? string.Empty,
                row.ExposureTime is double exposure ? ExposureFormatter.Format(exposure) : string.Empty,
                row.ExposureTime?.ToString(ExposureSecondsFormat, culture) ?? string.Empty,
                row.FNumber?.ToString(DecimalFormat, culture) ?? string.Empty,
                row.FocalLength?.ToString(DecimalFormat, culture) ?? string.Empty,
            ];
        }


        /// <summary>
        /// 値をカンマで区切って1行分を書く
        /// </summary>
        /// <param name="builder">書き込み先</param>
        /// <param name="fields">1行分の値</param>
        private static void AppendLine(StringBuilder builder, string[] fields)
        {
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(CsvSeparator);
                }

                builder.Append(Escape(fields[i]));
            }

            builder.Append(CsvLineBreak);
        }


        /// <summary>
        /// カンマ・ダブルクォート・改行を含む値を、ダブルクォートで囲む (値の中のダブルクォートは2つ重ねる)
        /// </summary>
        /// <param name="value">値</param>
        /// <returns>CSV に書ける形の値</returns>
        private static string Escape(string value)
        {
            if (value.IndexOfAny(CsvSpecialChars) < 0)
            {
                return value;
            }

            return CsvQuote + value.Replace(CsvQuote, CsvEscapedQuote) + CsvQuote;
        }
    }
}
