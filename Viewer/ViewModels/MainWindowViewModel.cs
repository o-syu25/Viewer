/// <summary>
/// - MainWindowViewModel.cs
/// - MainWindowのViewModel
/// </summary>

using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using Windows.Storage.Search;
using Windows.Storage.Streams;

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

            // 初期表示位置をピクチャーライブラリにする
            picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;

            // WinUI 3 では InitializeWithWindow が必要
            WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);

            // キャンセルされた場合は何もしない
            StorageFolder? folder = await picker.PickSingleFolderAsync();
            if (folder is null)
            {
                return;
            }

            FolderPath = folder.Path;
            await LoadFilesAsync(folder);
        }


        /// <summary>
        /// 指定フォルダーの画像ファイルを _files に読み込む
        /// </summary>
        /// <param name="folder">読み込み対象のフォルダー</param>
        private async Task LoadFilesAsync(StorageFolder folder)
        {
            // 前回の読み込み結果を破棄する
            _files.Clear();
            _currentIndex = -1;

            // 対象とする画像の拡張子を指定してファイルを列挙する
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
            if (_files.Count > 0)
            {
                await SelectFileAtAsync(0);
            }
        }
        #endregion ファイル

        #region 表示
        #region メタデータ
        /// <summary>
        /// メタデータ表示部の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsMetadataVisible { get; set; } = false;

        /// <summary>
        /// 選択中画像の撮影日時
        /// </summary>
        [ObservableProperty]
        public partial string MetaDateTaken { get; set; } = "-";

        /// <summary>
        /// 選択中画像のカメラ (メーカー + モデル)
        /// </summary>
        [ObservableProperty]
        public partial string MetaCamera { get; set; } = "-";

        /// <summary>
        /// 選択中画像のISO感度
        /// </summary>
        [ObservableProperty]
        public partial string MetaIso { get; set; } = "-";

        /// <summary>
        /// 選択中画像の露光時間
        /// </summary>
        [ObservableProperty]
        public partial string MetaExposure { get; set; } = "-";

        /// <summary>
        /// 選択中画像のF値
        /// </summary>
        [ObservableProperty]
        public partial string MetaFNumber { get; set; } = "-";

        /// <summary>
        /// 選択中画像の幅 (px)
        /// </summary>
        [ObservableProperty]
        public partial string MetaWidth { get; set; } = "-";

        /// <summary>
        /// 選択中画像の高さ (px)
        /// </summary>
        [ObservableProperty]
        public partial string MetaHeight { get; set; } = "-";

        /// <summary>
        /// 選択中画像のファイル名
        /// </summary>
        [ObservableProperty]
        public partial string MetaFileName { get; set; } = "-";

        /// <summary>
        /// 選択中画像のファイルサイズ
        /// </summary>
        [ObservableProperty]
        public partial string MetaFileSize { get; set; } = "-";


        /// <summary>
        /// StorageFile から画像メタデータを読み込んで表示用プロパティに設定する
        /// </summary>
        /// <param name="file">メタデータを取得する画像ファイル</param>
        private async Task LoadMetadataAsync(StorageFile file)
        {
            // ファイル名・ファイルサイズ
            MetaFileName = file.Name;
            BasicProperties basicProps = await file.GetBasicPropertiesAsync();
            MetaFileSize = FormatSize(basicProps.Size);

            // 撮影日時・カメラ・画像サイズ (ImageProperties から取得)
            ImageProperties imgProps = await file.Properties.GetImagePropertiesAsync();

            // 撮影日時が未設定の場合は "-" を表示する
            if (imgProps.DateTaken.Offset != default)
            {
                MetaDateTaken = imgProps.DateTaken.ToString("yyyy/MM/dd HH:mm:ss");
            }
            else
            {
                MetaDateTaken = "-";
            }

            // メーカー名とモデル名を結合して表示する
            string maker = imgProps.CameraManufacturer ?? "";
            string model = imgProps.CameraModel ?? "";
            if (string.IsNullOrEmpty(maker) && string.IsNullOrEmpty(model))
            {
                MetaCamera = "-";
            }
            else
            {
                MetaCamera = $"{maker} {model}".Trim();
            }

            MetaWidth = imgProps.Width > 0 ? imgProps.Width.ToString() : "-";
            MetaHeight = imgProps.Height > 0 ? imgProps.Height.ToString() : "-";

            // ISO・露光時間・F値 は ImageProperties に無いためシステムプロパティから取得する
            const string keyIso = "System.Photo.ISOSpeed";
            const string keyExposure = "System.Photo.ExposureTime";
            const string keyFNumber = "System.Photo.FNumber";
            IDictionary<string, object> extra = await file.Properties.RetrievePropertiesAsync(
                (string[])[keyIso, keyExposure, keyFNumber]);

            // ISO感度
            if (extra.TryGetValue(keyIso, out object? isoObj) && isoObj is ushort iso && iso > 0)
            {
                MetaIso = iso.ToString();
            }
            else
            {
                MetaIso = "-";
            }

            // 露光時間 (1秒未満は 1/N 秒の形式で表示する)
            if (extra.TryGetValue(keyExposure, out object? expObj) && expObj is double exp && exp > 0)
            {
                MetaExposure = exp < 1 ? $"1/{Math.Round(1 / exp)} 秒" : $"{exp:0.##} 秒";
            }
            else
            {
                MetaExposure = "-";
            }

            // F値
            if (extra.TryGetValue(keyFNumber, out object? fnObj) && fnObj is double fn && fn > 0)
            {
                MetaFNumber = $"F{fn:0.##}";
            }
            else
            {
                MetaFNumber = "-";
            }
        }


        /// <summary>
        /// バイト数を B / KB / MB の表示用文字列に変換する
        /// </summary>
        /// <param name="bytes">ファイルサイズ (バイト)</param>
        /// <returns>整形後の文字列</returns>
        private static string FormatSize(ulong bytes) => bytes switch
        {
            >= 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.0} MB",
            >= 1024        => $"{bytes / 1024.0:0.0} KB",
            _              => $"{bytes} B",
        };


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
        /// 読み込み済みの画像ファイル一覧 (内部管理)
        /// </summary>
        private readonly List<StorageFile> _files = [];

        /// <summary>
        /// 表示中の画像の _files 内インデックス (未選択時は -1)
        /// </summary>
        private int _currentIndex = -1;

        /// <summary>
        /// 中央ペインに表示する画像ソース
        /// </summary>
        [ObservableProperty]
        public partial BitmapImage? ImageSource { get; set; }


        /// <summary>
        /// StorageFile から BitmapImage を生成して ImageSource に設定する
        /// </summary>
        /// <param name="file">表示する画像ファイル</param>
        private async Task LoadImageAsync(StorageFile file)
        {
            BitmapImage bitmap = new();
            using IRandomAccessStreamWithContentType stream = await file.OpenReadAsync();
            await bitmap.SetSourceAsync(stream);
            ImageSource = bitmap;
        }


        /// <summary>
        /// 指定インデックスのファイルを選択して画像・メタデータを更新する
        /// </summary>
        /// <param name="index">_files 内のインデックス</param>
        private async Task SelectFileAtAsync(int index)
        {
            // 範囲外の場合は何もしない
            if (index < 0 || index >= _files.Count)
            {
                return;
            }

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
            // 先頭の場合はそれ以上戻らない
            if (_currentIndex > 0)
            {
                await SelectFileAtAsync(_currentIndex - 1);
            }
        }


        /// <summary>
        /// 次の画像に移動する（下矢印・右矢印キー）
        /// </summary>
        public async void SelectNext()
        {
            // 末尾の場合はそれ以上進まない
            if (_currentIndex < _files.Count - 1)
            {
                await SelectFileAtAsync(_currentIndex + 1);
            }
        }


        /// <summary>
        /// 現在選択中の画像をゴミ箱に移動してリストを更新する（Deleteキー / メニュー）
        /// </summary>
        public async Task DeleteSelectedAsync()
        {
            // 画像が選択されていない場合は何もしない
            if (_currentIndex < 0 || _currentIndex >= _files.Count)
            {
                return;
            }

            StorageFile target = _files[_currentIndex];

            // 削除後に表示する画像のインデックスを決める (末尾を削除した場合は1つ前)
            int nextIndex = -1;
            if (_files.Count > 1)
            {
                nextIndex = Math.Min(_currentIndex, _files.Count - 2);
            }

            // ゴミ箱へ移動する (StorageDeleteOption.Default = ゴミ箱)
            await target.DeleteAsync(StorageDeleteOption.Default);
            _files.RemoveAt(_currentIndex);

            if (nextIndex >= 0)
            {
                // 残りの画像がある場合は次の画像を表示する
                await SelectFileAtAsync(nextIndex);
            }
            else
            {
                // 画像が無くなった場合は表示をクリアする
                _currentIndex = -1;
                ImageSource = null;
                ImagePath = "画像が選択されていません";
                MetaFileName = "-";
                MetaFileSize = "-";
                MetaDateTaken = "-";
                MetaCamera = "-";
                MetaIso = "-";
                MetaExposure = "-";
                MetaFNumber = "-";
                MetaWidth = "-";
                MetaHeight = "-";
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
