/// <summary>
/// - ExportConstants.cs
/// - メタデータの CSV 出力に関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// メタデータの CSV 出力に関する定数
    /// </summary>
    public static class ExportConstants
    {
        /// <summary>
        /// CSV の見出しの行 (MetadataCsvWriter が書く値の順と合わせる)
        /// </summary>
        public static readonly string[] CsvHeaders =
        [
            "ファイル名",
            "フォルダー",
            "幅 (px)",
            "高さ (px)",
            "ファイルサイズ (バイト)",
            "撮影日時",
            "カメラ",
            "レンズ",
            "ISO",
            "シャッタースピード",
            "シャッタースピード (秒)",
            "F値",
            "焦点距離 (mm)",
        ];

        /// <summary>
        /// CSV の区切り文字
        /// </summary>
        public const string CsvSeparator = ",";

        /// <summary>
        /// CSV の改行 (Excel で開けるよう CRLF にする)
        /// </summary>
        public const string CsvLineBreak = "\r\n";

        /// <summary>
        /// CSV で値を囲む文字
        /// </summary>
        public const string CsvQuote = "\"";

        /// <summary>
        /// CSV の値の中に書くダブルクォート (2つ重ねる)
        /// </summary>
        public const string CsvEscapedQuote = "\"\"";

        /// <summary>
        /// ダブルクォートで囲む必要がある文字 (カンマ・ダブルクォート・改行)
        /// </summary>
        public static readonly char[] CsvSpecialChars = [',', '"', '\r', '\n'];

        /// <summary>
        /// シャッタースピード (秒) の数値書式 (1/8000 秒などの小さい値も丸めずに書けるよう、小数第10位まで)
        /// </summary>
        public const string ExposureSecondsFormat = "0.##########";

        /// <summary>
        /// CSV ファイルの拡張子
        /// </summary>
        public const string CsvFileExtension = ".csv";

        /// <summary>
        /// 保存ダイアログに表示する、ファイルの種類の名前
        /// </summary>
        public const string CsvFileTypeLabel = "CSV ファイル";

        /// <summary>
        /// 保存ダイアログの初期のファイル名 ({0}: 開いているフォルダーの名前)
        /// </summary>
        public const string CsvFileNameFormat = "{0}_metadata";

        /// <summary>
        /// CSV 出力のダイアログタイトル
        /// </summary>
        public const string ExportTitle = "メタデータを CSV に出力";

        /// <summary>
        /// 出力中にフッターに表示する進み具合 ({0}: 読み込んだ件数、{1}: 全体の件数)
        /// </summary>
        public const string ExportProgressFormat = "CSV に出力中 {0} / {1}";

        /// <summary>
        /// 出力が終わったときのメッセージ ({0}: 出力した件数、{1}: 保存したファイルのパス)
        /// </summary>
        public const string ExportResultFormat = "{0} 件のメタデータを出力しました。\n{1}";

        /// <summary>
        /// 読み込めなかった画像があったときのメッセージ
        /// ({0}: 出力した件数、{1}: 読み込めなかった件数、{2}: 保存したファイルのパス)
        /// </summary>
        public const string ExportResultWithFailureFormat =
            "{0} 件のメタデータを出力しました。\n"
            + "読み込めなかった画像 {1} 件は、ファイル名とフォルダーだけを出力しました。\n{2}";

        /// <summary>
        /// 出力を取り消したときのメッセージ
        /// </summary>
        public const string ExportCancelledText = "CSV への出力を取り消しました。";

        /// <summary>
        /// CSV ファイルを保存できなかったときのメッセージ
        /// </summary>
        public const string ExportFailedText =
            "CSV ファイルを保存できませんでした。ファイルが使用中でないか、保存先に書き込めるか確認してください。";
    }
}
