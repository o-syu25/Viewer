/// <summary>
/// - AppTheme.cs
/// - アプリの配色 (テーマ)
/// </summary>


namespace Viewer.Enums
{
    /// <summary>
    /// アプリの配色 (テーマ)
    /// 選んだテーマは保存し、次回の起動時にも使う
    /// </summary>
    public enum AppTheme
    {
        /// <summary>
        /// Windows の設定 (アプリモード) に合わせる (既定)
        /// </summary>
        System,

        /// <summary>
        /// ライト
        /// </summary>
        Light,

        /// <summary>
        /// ダーク
        /// </summary>
        Dark,
    }
}
