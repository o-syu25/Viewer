/// <summary>
/// - SettingsData.cs
/// - JSON に書き出す・読み込む設定の内容
/// </summary>

using Viewer.Enums;


namespace Viewer.Models
{
    /// <summary>
    /// JSON に書き出す・読み込む設定の内容
    /// 読み込むときは、ファイルに無い項目 (null) は変更しない
    /// </summary>
    public class SettingsData
    {
        /// <summary>
        /// テーマ
        /// </summary>
        public AppTheme? Theme { get; set; }

        /// <summary>
        /// 起動時にメインウィンドウで開く JPG フォルダー
        /// </summary>
        public string? JpgFolder { get; set; }

        /// <summary>
        /// 比較・リネームで RAW フォルダーの初期値にするフォルダー
        /// </summary>
        public string? RawFolder { get; set; }

        /// <summary>
        /// 振り分けで、フォルダーの初期値にするフォルダー
        /// </summary>
        public string? DistributeFolder { get; set; }

        /// <summary>
        /// ファイル名の一括変更の「検索する文字列」の既定値
        /// </summary>
        public string? RenameFindText { get; set; }

        /// <summary>
        /// ファイル名の一括変更の「任意の文字列」の既定値
        /// </summary>
        public string? RenamePrefix { get; set; }

        /// <summary>
        /// ファイル名の一括変更の「桁数」(連番) の既定値
        /// </summary>
        public int? RenameDigits { get; set; }
    }
}
