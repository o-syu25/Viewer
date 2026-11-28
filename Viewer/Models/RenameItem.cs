/// <summary>
/// - RenameItem.cs
/// - リネームのプレビュー1行分の情報
/// </summary>

using Windows.Storage;


namespace Viewer.Models
{
    /// <summary>
    /// リネームのプレビュー1行分の情報
    /// 変更前の名前、変更後の名前、状態 (変更・変更なし・エラー) を保持する
    /// </summary>
    public class RenameItem
    {
        /// <summary>
        /// 対象のファイル
        /// </summary>
        public StorageFile File { get; }

        /// <summary>
        /// 変更前のファイル名 (リネーム後も変わらない)
        /// </summary>
        public string OldName { get; }

        /// <summary>
        /// 変更後のファイル名
        /// </summary>
        public string NewName { get; }

        /// <summary>
        /// 状態の表示文言
        /// </summary>
        public string Status { get; }

        /// <summary>
        /// エラーがあるか (true の場合はリネームできない)
        /// </summary>
        public bool IsError { get; }

        /// <summary>
        /// 名前が変わるか (大文字小文字だけの違いも変更として扱う)
        /// </summary>
        public bool HasChange { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="file">対象のファイル</param>
        /// <param name="newName">変更後のファイル名</param>
        /// <param name="status">状態の表示文言</param>
        /// <param name="isError">エラーがあるか</param>
        public RenameItem(StorageFile file, string newName, string status, bool isError)
        {
            File = file;
            OldName = file.Name;
            NewName = newName;
            Status = status;
            IsError = isError;
            HasChange = !string.Equals(OldName, newName, StringComparison.Ordinal);
        }
    }
}
