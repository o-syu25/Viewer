/// <summary>
/// - ShortcutItem.cs
/// - ショートカット一覧の1行分の情報
/// </summary>


namespace Viewer.Models
{
    /// <summary>
    /// ショートカット一覧の1行分の情報 (キーと、その操作の内容)
    /// </summary>
    public class ShortcutItem
    {
        /// <summary>
        /// 操作するキー (例: "Ctrl+O")
        /// </summary>
        public string Keys { get; }

        /// <summary>
        /// 操作の内容
        /// </summary>
        public string Description { get; }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="keys">操作するキー</param>
        /// <param name="description">操作の内容</param>
        public ShortcutItem(string keys, string description)
        {
            Keys = keys;
            Description = description;
        }
    }
}
