using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Viewer.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        [ObservableProperty]
        public partial string Greeting { get; set; } = "Hello, WinUI!";

        [ObservableProperty]
        public partial int Counter { get; set; }

        [RelayCommand]
        private void Increment()
        {
            Counter++;
        }

        [RelayCommand]
        private void Decrement()
        {
            Counter--;
        }
    }
}
