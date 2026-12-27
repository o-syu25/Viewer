/// <summary>
/// - FileSortMode.cs
/// - 画像の一覧 (ファイル名一覧) の並び順
/// </summary>


namespace Viewer.Enums
{
    /// <summary>
    /// 画像の一覧 (ファイル名一覧) の並び順
    /// 矢印キー・Home / End・番号での移動も、この並び順に従う
    /// </summary>
    public enum FileSortMode
    {
        /// <summary>
        /// ファイル名の昇順 (大文字小文字は区別しない)
        /// </summary>
        NameAscending,

        /// <summary>
        /// ファイル名の降順 (大文字小文字は区別しない)
        /// </summary>
        NameDescending,

        /// <summary>
        /// チェック済みを先頭にする (チェック済みの中・チェックなしの中は、それぞれファイル名の昇順)
        /// </summary>
        CheckedFirst,

        /// <summary>
        /// 撮影日時の古い順 (撮影日時が同じ画像はファイル名の昇順。撮影日時が無い画像は最後にファイル名の昇順)
        /// </summary>
        DateTaken,

        /// <summary>
        /// 撮影日時の新しい順 (撮影日時が同じ画像はファイル名の昇順。撮影日時が無い画像は最後にファイル名の昇順)
        /// </summary>
        DateTakenDescending,
    }
}
