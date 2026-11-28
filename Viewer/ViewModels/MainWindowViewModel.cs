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
            if (folder is null) return;

            FolderPath = folder.Path;
            await LoadFilesAsync(folder);
        }

        /// <summary>
        /// 指定フォルダーの画像ファイルを _files に読み込む
        /// </summary>
        private async Task LoadFilesAsync(StorageFolder folder)
        {
            _files.Clear();
            _currentIndex = -1;

            QueryOptions queryOptions = new(
                CommonFileQuery.DefaultQuery,
                (string[])[".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".tif", ".webp", ".heic", ".heif"]
            );
            StorageFileQueryResult query = folder.CreateFileQueryWithOptions(queryOptions);
            IReadOnlyList<StorageFile> files = await query.GetFilesAsync();

            foreach (StorageFile file in files)
            {
                _files.Add(file);
            }

            // 先頭の画像を自動表示する
            if (_files.Count > 0) await SelectFileAtAsync(0);
        }
        #endregion ファイル

        #region 表示
        #region ファイルリスト
        // ファイルリスト機能は削除済み (ファイルナビゲーションは _files で内部管理)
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

        /// <summary>選択中画像のファイル名</summary>
        [ObservableProperty]
        public partial string MetaFileName { get; set; } = "-";

        /// <summary>選択中画像のファイルサイズ</summary>
        [ObservableProperty]
        public partial string MetaFileSize { get; set; } = "-";

        /// <summary>
        /// StorageFile から画像メタデータを読み込んで表示する
        /// </summary>
        private async Task LoadMetadataAsync(StorageFile file)
        {
            MetaFileName = file.Name;
            BasicProperties basicProps = await file.GetBasicPropertiesAsync();
            MetaFileSize = FileListItem.FormatSizePublic(basicProps.Size);

            ImageProperties imgProps = await file.Properties.GetImagePropertiesAsync();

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

            const string keyIso      = "System.Photo.ISOSpeed";
            const string keyExposure = "System.Photo.ExposureTime";
            const string keyFNumber  = "System.Photo.FNumber";
            var extra = await file.Properties.RetrievePropertiesAsync(
                (string[])[keyIso, keyExposure, keyFNumber]);

            MetaIso = extra.TryGetValue(keyIso, out object? isoObj) && isoObj is ushort iso && iso > 0
                ? iso.ToString() : "-";

            MetaExposure = extra.TryGetValue(keyExposure, out object? expObj) && expObj is double exp && exp > 0
                ? (exp < 1 ? $"1/{Math.Round(1 / exp)} 秒" : $"{exp:0.##} 秒") : "-";

            MetaFNumber = extra.TryGetValue(keyFNumber, out object? fnObj) && fnObj is double fn && fn > 0
                ? $"F{fn:0.##}" : "-";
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
        // 内部ファイルリスト・インデックス
        private readonly List<StorageFile> _files = [];
        private int _currentIndex = -1;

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
        /// 指定インデックスのファイルを選択して画像・メタデータを更新する
        /// </summary>
        private async Task SelectFileAtAsync(int index)
        {
            if (index < 0 || index >= _files.Count) return;
            _currentIndex = index;
            StorageFile file = _files[index];
            ImagePath = file.Path;
            await LoadImageAsync(file);
            await LoadMetadataAsync(file);
        }

        /// <summary>
        /// 前の画像に移動する（上矢印・左矢印キー）
        /// </summary>
        public async void SelectPrevious()
        {
            if (_currentIndex > 0) await SelectFileAtAsync(_currentIndex - 1);
        }

        /// <summary>
        /// 次の画像に移動する（下矢印・右矢印キー）
        /// </summary>
        public async void SelectNext()
        {
            if (_currentIndex < _files.Count - 1) await SelectFileAtAsync(_currentIndex + 1);
        }

        /// <summary>
        /// 現在選択中の画像をゴミ箱に移動してリストを更新する（Deleteキー / メニュー）
        /// </summary>
        public async Task DeleteSelectedAsync()
        {
            if (_currentIndex < 0 || _currentIndex >= _files.Count) return;

            StorageFile target = _files[_currentIndex];
            int nextIndex = _files.Count > 1
                ? Math.Min(_currentIndex, _files.Count - 2)
                : -1;

            // ゴミ箱へ移動（StorageDeleteOption.Default = ゴミ箱）
            await target.DeleteAsync(StorageDeleteOption.Default);
            _files.RemoveAt(_currentIndex);

            if (nextIndex >= 0)
                await SelectFileAtAsync(nextIndex);
            else
            {
                _currentIndex = -1;
                ImageSource = null;
                ImagePath = "画像が選択されていません";
                MetaFileName = "-"; MetaFileSize = "-"; MetaDateTaken = "-";
                MetaCamera = "-"; MetaIso = "-"; MetaExposure = "-";
                MetaFNumber = "-"; MetaWidth = "-"; MetaHeight = "-";
            }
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
