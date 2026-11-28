using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace Viewer.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        /// <summary>
        /// 現在開いている画像フォルダのパス
        /// </summary>
        [ObservableProperty]
        public partial string FolderPath { get; set; } = "フォルダーが選択されていません";

        /// <summary>
        /// メタデータ表示部の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsMetadataVisible { get; set; } = true;

        /// <summary>
        /// ヘッダーの「メタデータ」ボタンで表示/非表示を切り替える
        /// </summary>
        [RelayCommand]
        private void ToggleMetadata()
        {
            IsMetadataVisible = !IsMetadataVisible;
        }


        /// <summary>
        /// ヘッダーメニューの「フォルダーを開く」ボタンが押されたときに呼ばれるコマンド
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        private async Task PickFolderAsync()
        {
            FolderPicker picker = new();
            picker.FileTypeFilter.Add("*");

            // WinUI 3 では InitializeWithWindow が必要
            WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);

            StorageFolder folder = await picker.PickSingleFolderAsync();
            if (folder is not null)
            {
                FolderPath = folder.Path;
            }
        }
    }
}
