/// <summary>
/// - ShortcutConstants.cs
/// - ヘルプのショートカット一覧に関する定数
/// </summary>

using Viewer.Models;


namespace Viewer.Constants
{
    /// <summary>
    /// ヘルプのショートカット一覧に関する定数
    /// ショートカットを追加・変更したときは、この一覧も合わせて更新する
    /// </summary>
    public static class ShortcutConstants
    {
        /// <summary>
        /// ショートカット一覧のダイアログタイトル
        /// </summary>
        public const string ShortcutListTitle = "ショートカット一覧";

        /// <summary>
        /// ショートカット一覧の下に表示する注意書き
        /// </summary>
        public const string ShortcutListNoteText =
            "キーボードのショートカットは、メインウィンドウにフォーカスがあるときだけ使えます (Esc を除く)。"
            + "番号入力欄で入力している間は、矢印キー・Home・End・Delete・Space は文字の入力に使います。";

        /// <summary>
        /// 分類ごとのショートカット (ヘルプのショートカット一覧に表示する順)
        /// </summary>
        public static readonly ShortcutGroup[] ShortcutGroups =
        [
            new(
                "ファイル",
                [
                    new("Ctrl+O", "フォルダーを開く"),
                    new("F5", "最新の状態に更新 (フォルダーを読み直す。表示中の画像・チェックはそのまま)"),
                    new("Ctrl+E", "メタデータを CSV に出力 (チェックがあればチェックした画像、無ければすべて)"),
                    new("Delete", "表示中の画像を delete フォルダーへ移動"),
                    new("Ctrl+Delete", "チェックした画像をまとめて delete フォルダーへ移動"),
                    new("Ctrl+Z", "最後の削除・一括削除を元に戻す (別のフォルダーを開くまで)"),
                    new("Ctrl+Shift+C", "チェックした画像をフォルダーへコピー"),
                    new("Ctrl+Shift+M", "チェックした画像をフォルダーへ移動"),
                    new("Ctrl+W", "アプリを終了"),
                ]
            ),
            new(
                "画像の切り替え",
                [
                    new("↑ / ←", "前の画像"),
                    new("↓ / →", "次の画像"),
                    new("Home / End", "先頭 / 最後の画像"),
                    new("Ctrl+G", "番号入力欄へ移動 (Enter で移動、Esc で取り消し)"),
                ]
            ),
            new(
                "表示",
                [
                    new("Ctrl+I", "メタデータの表示/非表示"),
                    new("Ctrl+L", "ファイル名一覧の表示/非表示"),
                    new("Space", "表示中の画像のチェックを切り替え"),
                    new("Ctrl+A", "すべてチェック"),
                    new("Ctrl+Shift+A", "チェックをすべて外す"),
                    new("Ctrl+Shift+I", "チェックを反転"),
                    new("Ctrl++ / Ctrl+-", "拡大 / 縮小"),
                    new("Ctrl+0", "ウィンドウに合わせる"),
                    new("Ctrl+1", "等倍 (100%。画像の1ピクセルを画面の1ピクセルで表示)"),
                    new("Ctrl+Shift+T", "テーマを切り替え (Windows の設定に合わせる -> ライト -> ダーク の順)"),
                    new("マウスホイール", "ポインターの位置を中心に拡大 / 縮小"),
                    new("ダブルクリック", "拡大 / 元に戻す"),
                    new("ドラッグ", "拡大中の画像を移動"),
                ]
            ),
            new(
                "ウィンドウ",
                [
                    new("Ctrl+R", "ファイル名の一括変更 (リネーム) を開く"),
                    new("Ctrl+Shift+S", "RAW と JPG の振り分けを開く"),
                    new("Ctrl+K", "フォルダー比較を開く"),
                    new("Ctrl+D", "チェックした2枚の画像を並べて比較 (2枚チェックしたときだけ)"),
                    new("Ctrl+,", "設定を開く"),
                    new("F1", "ショートカット一覧を開く"),
                    new("Esc", "サブウィンドウ (一括変更・比較・振り分け・設定など) を閉じる"),
                ]
            ),
        ];
    }
}
