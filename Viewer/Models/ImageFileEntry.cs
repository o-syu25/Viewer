/// <summary>
/// - ImageFileEntry.cs
/// - メインウィンドウで表示する画像ファイル1件分の情報
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// メインウィンドウで表示する画像ファイル1件分の情報 (ファイル名一覧の1行分)
    /// フォルダーを開いたときにパスだけを先に集め、画像そのものは表示するときに読み込む
    /// </summary>
    public class ImageFileEntry
    {
        /// <summary>
        /// ファイルのフルパス
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// ファイル名 (ファイル名一覧に表示する)
        /// </summary>
        public string Name { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="path">ファイルのフルパス</param>
        public ImageFileEntry(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileName(path);
        }
    }
}
