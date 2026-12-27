/// <summary>
/// - MetadataConstants.cs
/// - 画像メタデータの取得・表示に関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// 画像メタデータの取得・表示に関する定数
    /// </summary>
    public static class MetadataConstants
    {
        /// <summary>
        /// 値が取得できなかったときに表示する文字
        /// </summary>
        public const string Placeholder = "-";

        /// <summary>
        /// ISO感度のシステムプロパティ名
        /// </summary>
        public const string IsoSpeedKey = "System.Photo.ISOSpeed";

        /// <summary>
        /// 露光時間のシステムプロパティ名
        /// </summary>
        public const string ExposureTimeKey = "System.Photo.ExposureTime";

        /// <summary>
        /// F値のシステムプロパティ名
        /// </summary>
        public const string FNumberKey = "System.Photo.FNumber";

        /// <summary>
        /// 焦点距離のシステムプロパティ名
        /// </summary>
        public const string FocalLengthKey = "System.Photo.FocalLength";

        /// <summary>
        /// レンズモデルのシステムプロパティ名
        /// </summary>
        public const string LensModelKey = "System.Photo.LensModel";

        /// <summary>
        /// 撮影日時のシステムプロパティ名 (撮影日時順の並べ替えで使う)
        /// </summary>
        public const string DateTakenKey = "System.Photo.DateTaken";

        /// <summary>
        /// 撮影日時が無い画像の ImageProperties.DateTaken の年 (FILETIME の 0 = 1601/01/01。この年以前は撮影日時が無いものとする)
        /// </summary>
        public const int NoDateTakenYear = 1601;

        /// <summary>
        /// 撮影日時順の並べ替えで、撮影日時を同時に読み込む画像の数
        /// </summary>
        public const int DateTakenLoadConcurrency = 8;

        /// <summary>
        /// 撮影日時の表示書式
        /// </summary>
        public const string DateTakenFormat = "yyyy/MM/dd HH:mm:ss";

        /// <summary>
        /// 露光時間・F値の数値表示書式 (小数第2位まで、末尾の 0 は省略)
        /// </summary>
        public const string DecimalFormat = "0.##";

        /// <summary>
        /// 1秒未満の露光時間の表示 ({0}: 1秒を露光時間で割った値。例: "1/250 s")
        /// </summary>
        public const string ExposureFractionFormat = "1/{0} s";

        /// <summary>
        /// 1秒以上の露光時間の表示 ({0}: 秒数。例: "2.5 s")
        /// </summary>
        public const string ExposureSecondsTextFormat = "{0} s";
    }
}
