/// <summary>
/// - ShortcutGroup.cs
/// - ショートカット一覧の分類1つ分の情報
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// ショートカット一覧の分類1つ分の情報 (分類名と、その分類のショートカット)
    /// </summary>
    public class ShortcutGroup
    {
        /// <summary>
        /// 分類名 (例: "ファイル")
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// この分類のショートカット
        /// </summary>
        public IReadOnlyList<ShortcutItem> Items { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="title">分類名</param>
        /// <param name="items">この分類のショートカット</param>
        public ShortcutGroup(string title, ShortcutItem[] items)
        {
            Title = title;
            Items = items;
        }
    }
}
