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
        /// テーマを切り替え、開いているすべてのウィンドウに反映して保存する
        /// </summary>
        /// <param name="theme">新しいテーマ</param>
        void SetTheme(AppTheme theme);
    }
}
