/// <summary>
/// - ImageMetadata.cs
/// - 画像1枚分のメタデータ (表示用に整形する前の値)
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// 画像1枚分のメタデータ (表示用に整形する前の値)
    /// フッターのメタデータ表示と CSV 出力で同じ値を使うため、取得できなかった項目は null にする
    /// </summary>
    public class ImageMetadata
    {
        /// <summary>
        /// ファイル名
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// ファイルがあるフォルダーのパス
        /// </summary>
        public string FolderPath { get; }

        /// <summary>
        /// 画像の幅 (px)
        /// </summary>
        public uint? Width { get; }

        /// <summary>
        /// 画像の高さ (px)
        /// </summary>
        public uint? Height { get; }

        /// <summary>
        /// ファイルサイズ (バイト)
        /// </summary>
        public ulong? FileSize { get; }

        /// <summary>
        /// 撮影日時
        /// </summary>
        public DateTimeOffset? DateTaken { get; }

        /// <summary>
        /// カメラ (メーカー + モデル)
        /// </summary>
        public string? Camera { get; }

        /// <summary>
        /// レンズモデル
        /// </summary>
        public string? LensModel { get; }

        /// <summary>
        /// ISO感度
        /// </summary>
        public ushort? Iso { get; }

        /// <summary>
        /// 露光時間 (シャッタースピード。秒)
        /// </summary>
        public double? ExposureTime { get; }

        /// <summary>
        /// F値
        /// </summary>
        public double? FNumber { get; }

        /// <summary>
        /// 焦点距離 (mm)
        /// </summary>
        public double? FocalLength { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="path">画像ファイルのフルパス</param>
        /// <param name="width">画像の幅 (px)</param>
        /// <param name="height">画像の高さ (px)</param>
        /// <param name="fileSize">ファイルサイズ (バイト)</param>
        /// <param name="dateTaken">撮影日時</param>
        /// <param name="camera">カメラ (メーカー + モデル)</param>
        /// <param name="lensModel">レンズモデル</param>
        /// <param name="iso">ISO感度</param>
        /// <param name="exposureTime">露光時間 (秒)</param>
        /// <param name="fNumber">F値</param>
        /// <param name="focalLength">焦点距離 (mm)</param>
        public ImageMetadata(
            string path,
            uint? width,
            uint? height,
            ulong? fileSize,
            DateTimeOffset? dateTaken,
            string? camera,
            string? lensModel,
            ushort? iso,
            double? exposureTime,
            double? fNumber,
            double? focalLength
        )
        {
            Name = System.IO.Path.GetFileName(path);
            FolderPath = System.IO.Path.GetDirectoryName(path) ?? string.Empty;
            Width = width;
            Height = height;
            FileSize = fileSize;
            DateTaken = dateTaken;
            Camera = camera;
            LensModel = lensModel;
            Iso = iso;
            ExposureTime = exposureTime;
            FNumber = fNumber;
            FocalLength = focalLength;
        }


        /// <summary>
        /// 画像を読み込めなかったときの、ファイル名とフォルダーだけを持つメタデータを作る
        /// </summary>
        /// <param name="path">画像ファイルのフルパス</param>
        /// <returns>ファイル名とフォルダー以外が null のメタデータ</returns>
        public static ImageMetadata CreateEmpty(string path)
        {
            return new ImageMetadata(path, null, null, null, null, null, null, null, null, null, null);
        }
    }
}
