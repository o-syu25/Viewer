/// <summary>
/// - DeleteUndoEntry.cs
/// - 元に戻す操作1回分の記録
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// 元に戻す操作1回分の記録 (削除なら1件、一括削除ならまとめて移動した分)
    /// </summary>
    public class DeleteUndoEntry
    {
        /// <summary>
        /// この操作で delete フォルダーへ移動したファイル
        /// </summary>
        public MovedFile[] Files { get; }

        /// <summary>
        /// メニューに表示する、何を元に戻すかの説明 (例: "元に戻す: IMG_001.jpg の削除")
        /// </summary>
        public string Description { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="files">この操作で delete フォルダーへ移動したファイル</param>
        /// <param name="description">メニューに表示する説明</param>
        public DeleteUndoEntry(MovedFile[] files, string description)
        {
            Files = files;
            Description = description;
        }
    }
}
