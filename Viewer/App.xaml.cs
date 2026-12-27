using Microsoft.UI.Xaml;

using Viewer.Services;

using Viewer.Views;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Viewer
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// The main application window. Use <c>App.Window</c> from any class that needs
        /// the window reference (for dialogs, pickers, interop, etc.).
        /// </summary>
        public static Window Window { get; private set; } = null!;

        /// <summary>
        /// The UI thread dispatcher. Use <c>App.DispatcherQueue</c> to marshal calls
        /// to the UI thread. Fully qualified to avoid CS0104 ambiguity with
        /// <see cref="Windows.System.DispatcherQueue"/>.
        /// </summary>
        public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;

        /// <summary>
        /// The native window handle (HWND). Use for file pickers,
        /// <c>DataTransferManager</c>, and any WinRT interop that requires
        /// <c>InitializeWithWindow</c>.
        /// </summary>
        public static nint WindowHandle =>
            WinRT.Interop.WindowNative.GetWindowHandle(Window);

        /// <summary>
        /// Initializes the singleton application object.
        /// </summary>
        public App()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Invoked when the application is launched.
        /// </summary>
        /// <param name="args">Details about the launch request and process.</param>
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            // テーマの切り替えとウィンドウの表示・管理を行うサービスを作成し、メインウィンドウへ渡す
            // (前回選んだテーマは ThemeService の作成時に読み込み、各ウィンドウを開くときに反映する)
            ThemeService themeService = new();
            SettingsService settingsService = new();
            WindowService windowService = new(themeService, settingsService);
            MainWindow mainWindow = new(windowService, themeService, settingsService);
            windowService.AttachMainWindow(mainWindow);

            Window = mainWindow;
            DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            Window.Activate();

            // 既定のフォルダーを作成し、設定の JPG フォルダーを開く (開けない場合は何も開かずに起動する)
            settingsService.EnsureDefaultFolders();
            _ = mainWindow.ViewModel.OpenStartupFolderAsync();
        }
    }
}
