/// <summary>
/// - ImageCompareViewModel.cs
/// - ImageCompareControlのViewModel
/// </summary>

using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

using Microsoft.UI.Xaml.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;

using Viewer.Helpers;

using Viewer.Models;

using static Viewer.Constants.ImageCompareConstants;
using static Viewer.Constants.MetadataConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.ViewModels.Controls
{
    /// <summary>
    /// 2枚並べて比較する画面 (ImageCompareControl) のViewModel
    /// メインウィンドウでチェックした2枚の画像を読み込み、左右に表示する
    /// </summary>
    public partial class ImageCompareViewModel : ObservableObject
    {
        /// <summary>
        /// 画像を読み込むごとに増やす番号 (古い読み込みの結果で、新しい画像を上書きしないために使う)
        /// </summary>
        private int _loadVersion = 0;

        /// <summary>
        /// 左に表示する画像 (読み込む前は null)
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanKeep))]
        public partial ComparedImage? LeftImage { get; set; }

        /// <summary>
        /// 右に表示する画像 (読み込む前は null)
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanKeep))]
        public partial ComparedImage? RightImage { get; set; }

        /// <summary>
        /// 「左を残す」「右を残す」を押せるか (2枚とも読み込みが終わっている場合。読み込めなかった画像も選べる)
        /// </summary>
        public bool CanKeep => LeftImage is not null && RightImage is not null;

        /// <summary>
        /// 左右の拡大・縮小とスクロールを連動させるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsViewLinked { get; set; } = true;


        /// <summary>
        /// 2枚の画像を読み込んで、左右に表示する
        /// 読み込み中に別の2枚で呼ばれた場合は、新しい方の結果だけを表示する
        /// </summary>
        /// <param name="leftPath">左に表示する画像のパス</param>
        /// <param name="rightPath">右に表示する画像のパス</param>
        public async Task LoadAsync(string leftPath, string rightPath)
        {
            int version = ++_loadVersion;

            // 画像の読み込みは UI スレッドで行う必要があるため、別スレッドにはせず並行して読み込む
            Task<ComparedImage> leftTask = LoadImageAsync(leftPath);
            Task<ComparedImage> rightTask = LoadImageAsync(rightPath);
            ComparedImage[] images = await Task.WhenAll(leftTask, rightTask);

            if (version != _loadVersion)
            {
                return;
            }

            LeftImage = images[0];
            RightImage = images[1];
        }


        /// <summary>
        /// 画像1枚を読み込み、表示する画像と情報をまとめる
        /// 読み込めなかった場合 (ファイルの破損・未対応の形式・移動や削除など) は、エラーメッセージを持たせる
        /// </summary>
        /// <param name="path">画像のパス</param>
        /// <returns>表示する画像1枚分の情報</returns>
        private static async Task<ComparedImage> LoadImageAsync(string path)
        {
            StorageFile file;
            BitmapImage bitmap = new();
            try
            {
                file = await StorageFile.GetFileFromPathAsync(path);
                using IRandomAccessStreamWithContentType stream = await file.OpenReadAsync();
                await bitmap.SetSourceAsync(stream);
            }
            catch (Exception)
            {
                return new ComparedImage(null, path, Placeholder, ImageLoadFailedText);
            }

            string infoText;
            try
            {
                infoText = await CreateInfoTextAsync(file);
            }
            catch (Exception)
            {
                infoText = Placeholder;
            }

            return new ComparedImage(bitmap, path, infoText, string.Empty);
        }


        /// <summary>
        /// 画像の情報 (サイズ・ファイルサイズ・撮影日時) の表示を作る (取得できない項目は "-")
        /// </summary>
        /// <param name="file">画像ファイル</param>
        /// <returns>画像の情報の表示</returns>
        private static async Task<string> CreateInfoTextAsync(StorageFile file)
        {
            BasicProperties basicProps = await file.GetBasicPropertiesAsync();
            ImageProperties imageProps = await file.Properties.GetImagePropertiesAsync();

            string width = imageProps.Width > 0 ? imageProps.Width.ToString() : Placeholder;
            string height = imageProps.Height > 0 ? imageProps.Height.ToString() : Placeholder;
            string dateTaken = ImageMetadataReader.ToDateTaken(imageProps.DateTaken)?.ToString(DateTakenFormat)
                ?? Placeholder;

            return string.Format(ImageInfoFormat, width, height, FileSizeFormatter.Format(basicProps.Size), dateTaken);
        }
    }
}
