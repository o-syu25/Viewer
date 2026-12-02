/// <summary>
/// - FolderChange.cs
/// - フォルダーの監視で検知した変更1件分の情報
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// フォルダーの監視で検知した変更1件分の情報 (追加・削除・リネーム)
    /// </summary>
    public class FolderChange
    {
        /// <summary>
        /// 変更の種類 (Created / Deleted / Renamed)
        /// </summary>
        public WatcherChangeTypes ChangeType { get; }

        /// <summary>
        /// 変更されたファイルのフルパス (リネームの場合は変更後のパス)
        /// </summary>
        public string FullPath { get; }

        /// <summary>
        /// リネームの場合の、変更前のフルパス (リネーム以外は null)
        /// </summary>
        public string? OldFullPath { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="changeType">変更の種類</param>
        /// <param name="fullPath">変更されたファイルのフルパス (リネームの場合は変更後のパス)</param>
        /// <param name="oldFullPath">リネームの場合の、変更前のフルパス (リネーム以外は null)</param>
        public FolderChange(WatcherChangeTypes changeType, string fullPath, string? oldFullPath)
        {
            ChangeType = changeType;
            FullPath = fullPath;
            OldFullPath = oldFullPath;
        }
    }
}
