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

                // サムネイルを取得 (リスト表示用)
                BitmapImage? thumbnail = null;
                try
                {
                    using var thumb = await file.GetThumbnailAsync(ThumbnailMode.PicturesView, 96);
                    if (thumb is not null)
                    {
                        thumbnail = new BitmapImage();
                        await thumbnail.SetSourceAsync(thumb);
                    }
                }
                catch
                {
                    // サムネイル取得失敗時は null のまま (プレースホルダー表示)
                }

                FileItems.Add(new FileListItem(file, props.Size, thumbnail));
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
                MetaDateTaken = "-";
                MetaCamera = "-";
                MetaIso = "-";
                MetaExposure = "-";
                MetaFNumber = "-";
                MetaWidth = "-";
                MetaHeight = "-";
                return;
            }

            ImagePath = value.File.Path;
            _ = LoadImageAsync(value.File);
            _ = LoadMetadataAsync(value.File);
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

        /// <summary>選択中画像の撮影日時</summary>
        [ObservableProperty]
        public partial string MetaDateTaken { get; set; } = "-";

        /// <summary>選択中画像のカメラ (メーカー + モデル)</summary>
        [ObservableProperty]
        public partial string MetaCamera { get; set; } = "-";

        /// <summary>選択中画像のISO感度</summary>
        [ObservableProperty]
        public partial string MetaIso { get; set; } = "-";

        /// <summary>選択中画像の露光時間</summary>
        [ObservableProperty]
        public partial string MetaExposure { get; set; } = "-";

        /// <summary>選択中画像のF値</summary>
        [ObservableProperty]
        public partial string MetaFNumber { get; set; } = "-";

        /// <summary>選択中画像の幅 (px)</summary>
        [ObservableProperty]
        public partial string MetaWidth { get; set; } = "-";

        /// <summary>選択中画像の高さ (px)</summary>
        [ObservableProperty]
        public partial string MetaHeight { get; set; } = "-";

        /// <summary>
        /// StorageFile から画像メタデータを読み込んで表示する
        /// </summary>
        private async Task LoadMetadataAsync(StorageFile file)
        {
            ImageProperties imgProps = await file.Properties.GetImagePropertiesAsync();

            // ImageProperties で取れる項目
            MetaDateTaken = imgProps.DateTaken.Offset != default
                ? imgProps.DateTaken.ToString("yyyy/MM/dd HH:mm:ss")
                : "-";

            string maker = imgProps.CameraManufacturer ?? "";
            string model = imgProps.CameraModel ?? "";
            MetaCamera = string.IsNullOrEmpty(maker) && string.IsNullOrEmpty(model)
                ? "-"
                : $"{maker} {model}".Trim();

            MetaWidth  = imgProps.Width  > 0 ? imgProps.Width.ToString()  : "-";
            MetaHeight = imgProps.Height > 0 ? imgProps.Height.ToString() : "-";

            // ISO / 露光時間 / F値 はシステムプロパティから取得
            const string keyIso      = "System.Photo.ISOSpeed";
            const string keyExposure = "System.Photo.ExposureTime";
            const string keyFNumber  = "System.Photo.FNumber";
            var extra = await file.Properties.RetrievePropertiesAsync(
                (string[])[keyIso, keyExposure, keyFNumber]);

            if (extra.TryGetValue(keyIso, out object? isoObj) && isoObj is ushort iso && iso > 0)
                MetaIso = iso.ToString();
            else
                MetaIso = "-";

            if (extra.TryGetValue(keyExposure, out object? expObj) && expObj is double exp && exp > 0)
                MetaExposure = exp < 1 ? $"1/{Math.Round(1 / exp)} 秒" : $"{exp:0.##} 秒";
            else
                MetaExposure = "-";

            if (extra.TryGetValue(keyFNumber, out object? fnObj) && fnObj is double fn && fn > 0)
                MetaFNumber = $"F{fn:0.##}";
            else
                MetaFNumber = "-";
        }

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
        /// 現在選択中の画像をゴミ箱に移動してリストを更新する（Deleteキー / メニュー）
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

        /// <summary>
        /// メニューから削除を呼び出す RelayCommand ラッパー
        /// </summary>
        [RelayCommand]
        private async Task DeleteAsync() => await DeleteSelectedAsync();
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
