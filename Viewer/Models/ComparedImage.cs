/// <summary>
/// - ComparedImage.cs
/// - 2枚並べて比較する画像1枚分の情報
/// </summary>

using Microsoft.UI.Xaml.Media.Imaging;


namespace Viewer.Models
{
    /// <summary>
    /// 2枚並べて比較する画像1枚分の情報 (表示する画像と、ファイル名・パス・サイズなどの表示)
    /// 画像を読み込めなかった場合は、画像の代わりにエラーメッセージを持つ
    /// </summary>
    public class ComparedImage
    {
        /// <summary>
        /// 表示する画像 (読み込めなかった場合は null)
        /// </summary>
        public BitmapImage? Image { get; }

        /// <summary>
        /// ファイル名
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// ファイルのフルパス
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// 画像の情報 (サイズ・ファイルサイズ・撮影日時) の表示
        /// </summary>
        public string InfoText { get; }

        /// <summary>
        /// 画像を読み込めなかったときのエラーメッセージ (読み込めた場合は空)
        /// </summary>
        public string ErrorText { get; }

        /// <summary>
        /// 画像を読み込めなかったか (true の間は、画像の代わりにエラーを表示する)
        /// </summary>
        public bool IsError => !string.IsNullOrEmpty(ErrorText);


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="image">表示する画像 (読み込めなかった場合は null)</param>
        /// <param name="path">ファイルのフルパス</param>
        /// <param name="infoText">画像の情報の表示</param>
        /// <param name="errorText">画像を読み込めなかったときのエラーメッセージ (読み込めた場合は空)</param>
        public ComparedImage(BitmapImage? image, string path, string infoText, string errorText)
        {
            Image = image;
            Path = path;
            Name = System.IO.Path.GetFileName(path);
            InfoText = infoText;
            ErrorText = errorText;
        }
    }
}
