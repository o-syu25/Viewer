/// <summary>
/// - ImageMetadataReader.cs
/// - 画像ファイルからメタデータを読み込む
/// </summary>

using Windows.Storage;
using Windows.Storage.FileProperties;

using Viewer.Models;

using static Viewer.Constants.MetadataConstants;


namespace Viewer.Helpers
{
    /// <summary>
    /// 画像ファイルからメタデータを読み込む (フッターのメタデータ表示と CSV 出力で共通に使う)
    /// 取得できなかった項目・値が 0 以下の項目は null にする
    /// </summary>
    public static class ImageMetadataReader
    {
        /// <summary>
        /// 画像ファイルからメタデータを読み込む
        /// ファイルを読み込めない場合は例外を投げる
        /// </summary>
        /// <param name="file">画像ファイル</param>
        /// <returns>画像のメタデータ</returns>
        public static async Task<ImageMetadata> ReadAsync(StorageFile file)
        {
            BasicProperties basicProps = await file.GetBasicPropertiesAsync();

            // 撮影日時・カメラ・画像サイズは ImageProperties から取得する
            ImageProperties imageProps = await file.Properties.GetImagePropertiesAsync();

            // ISO・露光時間・F値・焦点距離・レンズモデルは ImageProperties に無いためシステムプロパティから取得する
            IDictionary<string, object> extra = await file.Properties.RetrievePropertiesAsync(
                (string[])[IsoSpeedKey, ExposureTimeKey, FNumberKey, FocalLengthKey, LensModelKey]
            );

            // メーカー名とモデル名を結合する (どちらも無い場合は null)
            string camera = $"{imageProps.CameraManufacturer} {imageProps.CameraModel}".Trim();

            return new ImageMetadata(
                file.Path,
                imageProps.Width > 0 ? imageProps.Width : null,
                imageProps.Height > 0 ? imageProps.Height : null,
                basicProps.Size,
                ToDateTaken(imageProps.DateTaken),
                string.IsNullOrEmpty(camera) ? null : camera,
                extra.TryGetValue(LensModelKey, out object? lensObj) && lensObj is string lens ? lens : null,
                extra.TryGetValue(IsoSpeedKey, out object? isoObj) && isoObj is ushort iso && iso > 0 ? iso : null,
                GetPositiveDouble(extra, ExposureTimeKey),
                GetPositiveDouble(extra, FNumberKey),
                GetPositiveDouble(extra, FocalLengthKey)
            );
        }


        /// <summary>
        /// ImageProperties.DateTaken の値を、撮影日時として使えるかで振り分ける
        /// 撮影日時が無い画像は 1601/01/01 (FILETIME の 0) になるため、年で判定する
        /// (時差 (オフセット) では判定しない。UTC (+00:00) で記録された撮影日時も有効な値として扱う)
        /// </summary>
        /// <param name="dateTaken">ImageProperties.DateTaken の値</param>
        /// <returns>撮影日時 (撮影日時が無い場合は null)</returns>
        public static DateTimeOffset? ToDateTaken(DateTimeOffset dateTaken)
        {
            return dateTaken.Year > NoDateTakenYear ? dateTaken : null;
        }


        /// <summary>
        /// システムプロパティから、0 より大きい数値を取り出す
        /// </summary>
        /// <param name="extra">取得したシステムプロパティ</param>
        /// <param name="key">取り出すプロパティ名</param>
        /// <returns>0 より大きい数値 (無い場合・0 以下の場合は null)</returns>
        private static double? GetPositiveDouble(IDictionary<string, object> extra, string key)
        {
            if (extra.TryGetValue(key, out object? value) && value is double number && number > 0)
            {
                return number;
            }

            return null;
        }
    }
}
