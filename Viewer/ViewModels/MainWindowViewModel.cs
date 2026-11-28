/// <summary>
/// - MainWindowViewModel.cs
/// - MainWindowのViewModel
/// </summary>

using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using Windows.Storage.Search;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Models;

namespace Viewer.ViewModels
{
    /// <summary>
    /// MainWindowのViewModel
    /// </summary>
    public partial class MainWindowViewModel : ObservableObject
    {
        #region ヘッダー
        #region ファイル
        /// <summary>
        /// ヘッダーメニューの「フォルダーを開く」が押されたときのコマンド
        /// フォルダーを選択して画像ファイルを列挙する
        /// </summary>
        [RelayCommand]
        private async Task PickFolderAsync()
        {
            FolderPicker picker = new();
            picker.FileTypeFilter.Add("*");
            picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;

            // WinUI 3 では InitializeWithWindow が必要
            WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);

            StorageFolder? folder = await picker.PickSingleFolderAsync();
            if (folder is null)
            {
                return;
            }

            FolderPath = folder.Path;
            await LoadFilesAsync(folder);
        }


        /// <summary>
        /// 指定フォルダーの画像ファイルを FileItems に読み込む
        /// </summary>
        private async Task LoadFilesAsync(StorageFolder folder)
        {
            FileItems.Clear();
            SelectedItem = null;

            QueryOptions queryOptions = new(
                CommonFileQuery.DefaultQuery,
                (string[])[".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".tif", ".webp", ".heic", ".heif"]
            );
            StorageFileQueryResult query = folder.CreateFileQueryWithOptions(queryOptions);
            IReadOnlyList<StorageFile> files = await query.GetFilesAsync();

            foreach (StorageFile file in files)
            {
                BasicProperties props = await file.GetBasicPropertiesAsync();
                FileItems.Add(new FileListItem(file, props.Size));
            }

            // 先頭の画像を自動選択して中央に表示する
            if (FileItems.Count > 0)
            {
                SelectedItem = FileItems[0];
            }
        }
        #endregion ファイル

        #region 表示
        #region ファイルリスト
        /// <summary>
        /// ファイルリスト表示部の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsFileListVisible { get; set; } = false;

        /// <summary>
        /// 左ペインに表示する画像ファイルの一覧
        /// </summary>
        public ObservableCollection<FileListItem> FileItems { get; } = [];

        /// <summary>
        /// 現在選択中のファイルリスト項目
        /// </summary>
        [ObservableProperty]
        public partial FileListItem? SelectedItem { get; set; }


        /// <summary>
        /// SelectedItem 変更時に画像・パスを更新する
        /// </summary>
        partial void OnSelectedItemChanged(FileListItem? value)
        {
            if (value is null)
            {
                ImageSource = null;
                ImagePath = "画像が選択されていません";
                return;
            }

            ImagePath = value.File.Path;
            _ = LoadImageAsync(value.File);
        }


        /// <summary>
        /// ファイルリストの表示/非表示を切り替える
        /// </summary>
        [RelayCommand]
        private void ToggleFileList() => IsFileListVisible = !IsFileListVisible;
        #endregion ファイルリスト

        #region メタデータ
        /// <summary>
        /// メタデータ表示部の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsMetadataVisible { get; set; } = false;

        /// <summary>
        /// メタデータの表示/非表示を切り替える
        /// </summary>
        [RelayCommand]
        private void ToggleMetadata() => IsMetadataVisible = !IsMetadataVisible;
        #endregion メタデータ
        #endregion 表示
        #endregion ヘッダー

        #region 画像表示
        /// <summary>
        /// 中央ペインに表示する画像ソース
        /// </summary>
        [ObservableProperty]
        public partial BitmapImage? ImageSource { get; set; }

        /// <summary>
        /// StorageFile から BitmapImage を生成して ImageSource に設定する
        /// </summary>
        private async Task LoadImageAsync(StorageFile file)
        {
            BitmapImage bitmap = new();
            using var stream = await file.OpenReadAsync();
            await bitmap.SetSourceAsync(stream);
            ImageSource = bitmap;
        }

        /// <summary>
        /// 前の画像に移動する（上矢印・左矢印キー）
        /// </summary>
        public void SelectPrevious()
        {
            if (FileItems.Count == 0 || SelectedItem is null) return;
            int index = FileItems.IndexOf(SelectedItem);
            if (index > 0) SelectedItem = FileItems[index - 1];
        }

        /// <summary>
        /// 次の画像に移動する（下矢印・右矢印キー）
        /// </summary>
        public void SelectNext()
        {
            if (FileItems.Count == 0 || SelectedItem is null) return;
            int index = FileItems.IndexOf(SelectedItem);
            if (index < FileItems.Count - 1) SelectedItem = FileItems[index + 1];
        }

        /// <summary>
        /// 現在選択中の画像をゴミ箱に移動してリストを更新する（Deleteキー）
        /// </summary>
        public async Task DeleteSelectedAsync()
        {
            if (SelectedItem is null) return;

            int index = FileItems.IndexOf(SelectedItem);
            FileListItem target = SelectedItem;

            // 削除前に次に表示する項目を決める
            FileListItem? next = FileItems.Count > 1
                ? FileItems[index < FileItems.Count - 1 ? index + 1 : index - 1]
                : null;

            // ゴミ箱へ移動（StorageDeleteOption.Default = ゴミ箱）
            await target.File.DeleteAsync(StorageDeleteOption.Default);

            FileItems.Remove(target);
            SelectedItem = next;
        }
        #endregion 画像表示

        #region フッター
        /// <summary>
        /// 現在開いているフォルダーのパス
        /// </summary>
        [ObservableProperty]
        public partial string FolderPath { get; set; } = "フォルダーが選択されていません";

        /// <summary>
        /// 現在選択中の画像のパス
        /// </summary>
        [ObservableProperty]
        public partial string ImagePath { get; set; } = "画像が選択されていません";
        #endregion フッター
    }
}
