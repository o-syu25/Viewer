/// <summary>
/// - MovedFile.cs
/// - delete フォルダーへ移動したファイル1件分の記録
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// delete フォルダーへ移動したファイル1件分の記録 (元に戻すときに使う)
    /// </summary>
    public class MovedFile
    {
        /// <summary>
        /// 移動する前のフルパス (元に戻す先)
        /// </summary>
        public string OriginalPath { get; }

        /// <summary>
        /// 移動した後のフルパス (同じ名前があって連番が付いた場合は、その名前)
        /// </summary>
        public string MovedPath { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="originalPath">移動する前のフルパス</param>
        /// <param name="movedPath">移動した後のフルパス</param>
        public MovedFile(string originalPath, string movedPath)
        {
            OriginalPath = originalPath;
            MovedPath = movedPath;
        }
    }
}
