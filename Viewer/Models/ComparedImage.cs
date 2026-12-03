/// <summary>
/// - ComparedImage.cs
/// - 2枚並べて比較する画像1枚分の情報
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// 2枚並べて比較する画像1枚分の情報 (表示する画像と、ファイル名・パス・サイズなどの表示)
    /// </summary>
    public class ComparedImage
    {
        /// <summary>
        /// 表示する画像の URI
        /// </summary>
        public Uri ImageUri { get; }

        /// <summary>
        /// ファイル名
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// ファイルのフルパス
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// 画像の情報 (サイズ・ファイルサイズ・撮影日時など) の表示
        /// </summary>
        public string InfoText { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="imageUri">表示する画像の URI</param>
        /// <param name="name">ファイル名</param>
        /// <param name="path">ファイルのフルパス</param>
        /// <param name="infoText">画像の情報の表示</param>
        public ComparedImage(Uri imageUri, string name, string path, string infoText)
        {
            ImageUri = imageUri;
            Name = name;
            Path = path;
            InfoText = infoText;
        }
    }
}
