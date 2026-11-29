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
        /// 撮影日時の表示書式
        /// </summary>
        public const string DateTakenFormat = "yyyy/MM/dd HH:mm:ss";

        /// <summary>
        /// 露光時間・F値の数値表示書式 (小数第2位まで、末尾の 0 は省略)
        /// </summary>
        public const string DecimalFormat = "0.##";
    }
}
