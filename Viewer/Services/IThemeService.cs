/// <summary>
/// - IThemeService.cs
/// - テーマ (ライト・ダーク) の切り替えを行うサービスのインターフェース
/// </summary>

using Viewer.Enums;


namespace Viewer.Services
{
    /// <summary>
    /// テーマ (ライト・ダーク) の切り替えを行うサービス
    /// ViewModel はこのインターフェースを通してテーマを切り替え、Views を直接参照しない
    /// </summary>
    public interface IThemeService
    {
        /// <summary>
        /// 現在のテーマ
        /// </summary>
        AppTheme Theme { get; }

        /// <summary>
        /// テーマが切り替わったときに通知するイベント (表示メニューと設定画面のどちらで切り替えても、
        /// もう一方の表示を合わせるために使う)
        /// </summary>
        event Action<AppTheme>? ThemeChanged;


        /// <summary>
        /// テーマを切り替え、開いているすべてのウィンドウに反映して保存する
        /// </summary>
        /// <param name="theme">新しいテーマ</param>
        void SetTheme(AppTheme theme);
    }
}
