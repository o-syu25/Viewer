/// <summary>
/// - MainWindowViewModel.cs
/// - MainWindowのViewModel
/// </summary>

using Windows.Storage;
using Windows.Storage.Pickers;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;


namespace Viewer.ViewModels
{
    /// <summary>
    /// MainWindowのViewModel
    /// </summary>
    public partial class MainWindowViewModel : ObservableObject
    {
        #region ヘッダー
        #region ファイルリスト
        /// <summary>
        /// ファイルリスト表示部の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsFileListVisible { get; set; } = true;


        /// <summary>
        /// ヘッダーの「ファイル」ボタンで表示/非表示を切り替える
        /// </summary>
        [RelayCommand]
        private void ToggleFileList()
        {
            IsFileListVisible = !IsFileListVisible;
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
        #endregion

        #region メタデータリスト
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
        #endregion
        #endregion

        #region メイン
        #endregion

        #region フッター
        /// <summary>
        /// 現在開いている画像フォルダのパス
        /// </summary>
        [ObservableProperty]
        public partial string FolderPath { get; set; } = "フォルダーが選択されていません";

        /// <summary>
        /// フッターに表示する現在選択中の画像パス
        /// </summary>
        [ObservableProperty]
        public partial string ImagePath { get; set; } = "画像が選択されていません";
        #endregion
    }
}
