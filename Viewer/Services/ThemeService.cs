/// <summary>
/// - ThemeService.cs
/// - テーマ (ライト・ダーク) の切り替えを行うサービス
/// </summary>

using Windows.Storage;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

using Viewer.Enums;

using static Viewer.Constants.ThemeConstants;


namespace Viewer.Services
{
    /// <summary>
    /// テーマ (ライト・ダーク) の切り替えを行うサービス
    /// 登録したウィンドウの画面とタイトルバーにテーマを反映し、選んだテーマをアプリの設定に保存する
    /// </summary>
    public class ThemeService : IThemeService
    {
        /// <summary>
        /// テーマを反映するウィンドウ (閉じたウィンドウは取り除く)
        /// </summary>
        private readonly List<Window> _windows = [];

        /// <summary>
        /// 現在のテーマ
        /// </summary>
        public AppTheme Theme { get; private set; }

        /// <summary>
        /// テーマが切り替わったときに通知するイベント
        /// </summary>
        public event Action<AppTheme>? ThemeChanged;


        /// <summary>
        /// コンストラクタ
        /// 前回選んだテーマを読み込む (保存されていない場合は Windows の設定に合わせる)
        /// </summary>
        public ThemeService()
        {
            Theme = LoadTheme();
        }


        /// <summary>
        /// テーマを反映するウィンドウを登録し、現在のテーマを反映する
        /// ウィンドウの Content を設定した後 (InitializeComponent の後) に呼ぶ
        /// </summary>
        /// <param name="window">登録するウィンドウ</param>
        public void RegisterWindow(Window window)
        {
            _windows.Add(window);
            window.Closed += OnWindowClosed;
            ApplyTheme(window);
        }


        /// <summary>
        /// テーマを切り替え、開いているすべてのウィンドウに反映して保存する
        /// </summary>
        /// <param name="theme">新しいテーマ</param>
        public void SetTheme(AppTheme theme)
        {
            if (theme == Theme)
            {
                return;
            }

            Theme = theme;
            foreach (Window window in _windows)
            {
                ApplyTheme(window);
            }

            SaveTheme(theme);
            ThemeChanged?.Invoke(theme);
        }


        /// <summary>
        /// ウィンドウの画面とタイトルバーに現在のテーマを反映する
        /// </summary>
        /// <param name="window">反映するウィンドウ</param>
        private void ApplyTheme(Window window)
        {
            // 画面の色は ThemeResource で指定しているため、ルート要素のテーマを変えると全体が切り替わる
            if (window.Content is FrameworkElement root)
            {
                root.RequestedTheme = Theme switch
                {
                    AppTheme.Light => ElementTheme.Light,
                    AppTheme.Dark => ElementTheme.Dark,
                    _ => ElementTheme.Default,
                };
            }

            // 最小化・最大化・閉じるボタンは画面のテーマに追従しないため、タイトルバーにも指定する
            window.AppWindow.TitleBar.PreferredTheme = Theme switch
            {
                AppTheme.Light => TitleBarTheme.Light,
                AppTheme.Dark => TitleBarTheme.Dark,
                _ => TitleBarTheme.UseDefaultAppMode,
            };
        }


        /// <summary>
        /// 前回選んだテーマをアプリの設定から読み込む
        /// </summary>
        /// <returns>保存されているテーマ (保存されていない・読み込めない場合は Windows の設定に合わせる)</returns>
        private static AppTheme LoadTheme()
        {
            try
            {
                if (ApplicationData.Current.LocalSettings.Values[ThemeSettingKey] is string value
                    && Enum.TryParse(value, out AppTheme theme)
                    && Enum.IsDefined(theme))
                {
                    return theme;
                }
            }
            catch (Exception)
            {
                // パッケージとして実行していない場合などはアプリの設定を使えないため、既定のテーマにする
            }

            return AppTheme.System;
        }


        /// <summary>
        /// 選んだテーマをアプリの設定に保存する (次回の起動時に使う)
        /// </summary>
        /// <param name="theme">保存するテーマ</param>
        private static void SaveTheme(AppTheme theme)
        {
            try
            {
                ApplicationData.Current.LocalSettings.Values[ThemeSettingKey] = theme.ToString();
            }
            catch (Exception)
            {
                // 保存できなくても、起動している間は選んだテーマで表示を続ける
            }
        }


        /// <summary>
        /// ウィンドウが閉じられたときに、テーマを反映するウィンドウから取り除く
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnWindowClosed(object sender, WindowEventArgs args)
        {
            if (sender is Window window)
            {
                window.Closed -= OnWindowClosed;
                _windows.Remove(window);
            }
        }
    }
}
