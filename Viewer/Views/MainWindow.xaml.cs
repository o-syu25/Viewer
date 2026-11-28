using Microsoft.UI.Xaml;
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
        }
    }
}
