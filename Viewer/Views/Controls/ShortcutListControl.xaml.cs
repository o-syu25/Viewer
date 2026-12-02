/// <summary>
/// - ShortcutListControl.xaml.cs
/// - ShortcutListControlのコードビハインド
/// </summary>

using Microsoft.UI.Xaml.Controls;

using Viewer.Models;

using static Viewer.Constants.ShortcutConstants;


namespace Viewer.Views.Controls
{
    /// <summary>
    /// ショートカット一覧を表示する UserControl (ヘルプメニュー・F1 で開くダイアログの中身)
    /// 表示するだけで操作は持たないため、ViewModel は使わずに定数の一覧をそのまま表示する
    /// </summary>
    public sealed partial class ShortcutListControl : UserControl
    {
        /// <summary>
        /// 分類ごとのショートカット
        /// </summary>
        public IReadOnlyList<ShortcutGroup> Groups { get; } = ShortcutGroups;

        /// <summary>
        /// 一覧の下に表示する注意書き
        /// </summary>
        public string NoteText { get; } = ShortcutListNoteText;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        public ShortcutListControl()
        {
            InitializeComponent();
        }
    }
}
