/// <summary>
/// - DistributeItem.cs
/// - 振り分けのプレビュー1行分の情報
/// </summary>

using Viewer.Enums;


namespace Viewer.Models
{
    /// <summary>
    /// 振り分けのプレビュー1行分の情報
    /// 移動するファイル、移動先のフォルダー名、状態 (移動・エラー) を保持する
    /// </summary>
    public class DistributeItem
    {
        /// <summary>
        /// 移動するファイルのフルパス
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// 移動するファイルのファイル名
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// ファイルの種類 (RAW / JPG)
        /// </summary>
        public DistributeKind Kind { get; }

        /// <summary>
        /// 移動先のフォルダー名 (開いているフォルダーの中に作る)
        /// </summary>
        public string FolderName { get; }

        /// <summary>
        /// 移動先の表示 (プレビューに表示する)
        /// </summary>
        public string Destination { get; }

        /// <summary>
        /// 状態の表示文言
        /// </summary>
        public string Status { get; }

        /// <summary>
        /// エラーがあるか (true の場合は振り分けできない)
        /// </summary>
        public bool IsError { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="path">移動するファイルのフルパス</param>
        /// <param name="kind">ファイルの種類</param>
        /// <param name="folderName">移動先のフォルダー名</param>
        /// <param name="destination">移動先の表示</param>
        /// <param name="status">状態の表示文言</param>
        /// <param name="isError">エラーがあるか</param>
        public DistributeItem(
            string path,
            DistributeKind kind,
            string folderName,
            string destination,
            string status,
            bool isError
        )
        {
            Path = path;
            Name = System.IO.Path.GetFileName(path);
            Kind = kind;
            FolderName = folderName;
            Destination = destination;
            Status = status;
            IsError = isError;
        }
    }
}
