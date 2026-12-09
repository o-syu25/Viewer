/// <summary>
/// - DialogThemeHelper.cs
/// - ダイアログに、表示先の画面と同じテーマを指定する
/// </summary>

using Microsoft.UI.Xaml;


namespace Viewer.Helpers
{
    /// <summary>
    /// ダイアログに、表示先の画面と同じテーマを指定する
    /// ContentDialog は画面のルート要素のテーマを引き継がないため、表示する前に指定する
    /// (メインウィンドウの ViewModel と、各ウィンドウの画面で共通に使う)
    /// </summary>
    public static class DialogThemeHelper
    {
        /// <summary>
        /// 表示先の画面のテーマを取得する
        /// </summary>
        /// <param name="xamlRoot">ダイアログの表示先</param>
        /// <returns>表示先の画面のルート要素のテーマ (取得できない場合は既定)</returns>
        public static ElementTheme GetTheme(XamlRoot xamlRoot)
        {
            if (xamlRoot.Content is FrameworkElement root)
            {
                return root.RequestedTheme;
            }

            return ElementTheme.Default;
        }
    }
}
