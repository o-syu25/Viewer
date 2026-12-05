/// <summary>
/// - RestoreResult.cs
/// - 削除を元に戻したときの、ファイル1件分の結果
/// </summary>


namespace Viewer.Enums
{
    /// <summary>
    /// 削除を元に戻したときの、ファイル1件分の結果
    /// </summary>
    public enum RestoreResult
    {
        /// <summary>
        /// 元の場所に戻した
        /// </summary>
        Restored,

        /// <summary>
        /// 元の場所に同じ名前のファイルがあるため、戻さなかった (上書き・名前の変更はしない)
        /// </summary>
        NameConflict,

        /// <summary>
        /// delete フォルダーに見つからない・使用中などで、戻せなかった
        /// </summary>
        Failed,
    }
}
