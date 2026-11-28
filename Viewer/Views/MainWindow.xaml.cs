using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Viewer.ViewModels;

namespace Viewer.Views
{
    /// <summary>
    /// The application window. Hosts all UI directly (no Frame/Page navigation).
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public MainWindowViewModel ViewModel { get; } = new();

        public MainWindow()
        {
            InitializeComponent();

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            AppWindow.SetIcon("Assets/AppIcon.ico");

            // キーボード操作をウィンドウ全体で受け取る
            Content.KeyDown += OnKeyDownHandler;
        }

        /// <summary>
        /// 矢印キーで前後の画像に移動、Deleteキーでゴミ箱に移動する
        /// Ctrl+O でフォルダー選択ダイアログを開く
        /// </summary>
        private void OnKeyDownHandler(object sender, KeyRoutedEventArgs e)
        {
            // Ctrl+O: フォルダー選択
            var ctrl = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
                Windows.System.VirtualKey.Control);
            if (ctrl.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)
                && e.Key == Windows.System.VirtualKey.O)
            {
                ViewModel.PickFolderCommand.Execute(null);
                e.Handled = true;
                return;
            }

            switch (e.Key)
            {
                case Windows.System.VirtualKey.Up:
                case Windows.System.VirtualKey.Left:
                    ViewModel.SelectPrevious();
                    e.Handled = true;
                    break;

                case Windows.System.VirtualKey.Down:
                case Windows.System.VirtualKey.Right:
                    ViewModel.SelectNext();
                    e.Handled = true;
                    break;

                case Windows.System.VirtualKey.Delete:
                    _ = ViewModel.DeleteSelectedAsync();
                    e.Handled = true;
                    break;
            }
        }
    }
}
