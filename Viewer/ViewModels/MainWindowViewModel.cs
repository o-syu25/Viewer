/// <summary>
/// - MainWindowViewModel.cs
/// - MainWindowのViewModel
/// </summary>

using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using Windows.Storage.Search;
using Windows.Storage.Streams;
using Windows.System;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Models;

using Viewer.Services;

using static Viewer.Constants.FileConstants;
using static Viewer.Constants.MetadataConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.ViewModels
{
    /// <summary>
    /// MainWindowのViewModel
    /// </summary>
    public partial class MainWindowViewModel : ObservableObject
    {
        #region 初期化
        /// <summary>
        /// ウィンドウの表示・管理を行うサービス
        /// </summary>
        private readonly IWindowService _windowService;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="windowService">ウィンドウの表示・管理を行うサービス</param>
        public MainWindowViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            // リネームウィンドウでファイル名が変わったら、必要に応じて画像の一覧を読み直す
            _windowService.FolderRenamed += OnFolderRenamed;
        }
        #endregion 初期化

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
            picker.FileTypeFilter.Add(FolderPickerFilterAll);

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

            // 画像が1件もないフォルダーの場合は、エラーを表示して現在開いているフォルダーのままにする
            if (!await HasImageFilesAsync(folder))
            {
                await ShowDialogAsync(OpenFolderTitle, $"{NoImageFilesText}\n{folder.Path}", null);
                return;
            }

            // 比較機能・エクスプローラーで開く機能で参照できるよう、開いたフォルダーを保持する
            _currentFolder = folder;
            OpenFolderInExplorerCommand.NotifyCanExecuteChanged();
            UpdateComparePaths();
            FolderPath = folder.Path;
            await LoadFilesAsync(folder);
        }


        /// <summary>
        /// 指定フォルダーの画像ファイルを _files に読み込む
        /// 先頭のファイルだけを先に取得して表示し、残りは一定数ずつ順次追加する
        /// すべて読み込むまでは IsFolderLoaded が false になる
        /// </summary>
        /// <param name="folder">読み込み対象のフォルダー</param>
        private async Task LoadFilesAsync(StorageFolder folder)
        {
            // 読み込み中の前回の処理があれば中止する
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            CancellationTokenSource cts = new();
            _loadCts = cts;
            CancellationToken token = cts.Token;

            // 前回の読み込み結果を破棄し、読み込み中の状態にする
            _files.Clear();
            _currentIndex = NoSelectionIndex;
            _isLoading = true;
            IsFolderLoaded = false;

            // 対象とする画像の拡張子を指定してクエリを作成する
            QueryOptions queryOptions = new(
                CommonFileQuery.DefaultQuery,
                ImageExtensions
            );
            StorageFileQueryResult query = folder.CreateFileQueryWithOptions(queryOptions);

            // 先頭のファイルだけを先に取得する
            IReadOnlyList<StorageFile> firstFiles = await query.GetFilesAsync(0, FirstBatchSize);
            if (token.IsCancellationRequested)
            {
                return;
            }

            // 先頭の画像を表示する (画像の読み込みは待たず、残りの列挙と並行して進める)
            _files.AddRange(firstFiles);
            Task showFirstTask = Task.CompletedTask;
            if (_files.Count > 0)
            {
                showFirstTask = SelectFileAtAsync(0);
            }

            // 残りのファイルを一定数ずつ取得して追加する (取得数が満たない場合は最後まで読み込んだ)
            if (firstFiles.Count == FirstBatchSize)
            {
                IReadOnlyList<StorageFile> batch;
                do
                {
                    batch = await query.GetFilesAsync((uint)_files.Count, LoadBatchSize);
                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    _files.AddRange(batch);
                }
                while (batch.Count == LoadBatchSize);
            }

            // すべて読み込んだことを通知する
            _isLoading = false;
            IsFolderLoaded = true;
            await showFirstTask;
        }


        /// <summary>
        /// フォルダー直下に、表示対象の画像ファイルが1件以上あるかを返す
        /// 全件を数えると時間がかかるため、先頭の1件だけを取得して判定する
        /// </summary>
        /// <param name="folder">確認するフォルダー</param>
        /// <returns>画像ファイルが1件以上あれば true</returns>
        private static async Task<bool> HasImageFilesAsync(StorageFolder folder)
        {
            QueryOptions queryOptions = new(
                CommonFileQuery.DefaultQuery,
                ImageExtensions
            );
            StorageFileQueryResult query = folder.CreateFileQueryWithOptions(queryOptions);
            IReadOnlyList<StorageFile> files = await query.GetFilesAsync(0, FirstBatchSize);
            return files.Count > 0;
        }


        /// <summary>
        /// リネームしたフォルダーが現在開いているフォルダーと同じ場合に、画像の一覧を読み込み直す
        /// </summary>
        /// <param name="folderPath">リネームしたフォルダーのパス</param>
        private async Task ReloadIfCurrentFolderAsync(string folderPath)
        {
            // 現在開いているフォルダー以外の場合は何もしない
            if (_currentFolder is null
                || !string.Equals(_currentFolder.Path, folderPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            await LoadFilesAsync(_currentFolder);
        }
        #endregion ファイル

        #region 終了
        /// <summary>
        /// ヘッダーメニューの「終了」が押されたとき (Ctrl+W) のコマンド
        /// </summary>
        [RelayCommand]
        private void Exit() => _windowService.Exit();
        #endregion 終了

        #region リネーム
        /// <summary>
        /// ヘッダーメニューの「ファイル名の一括変更」が押されたときのコマンド
        /// リネームウィンドウを開く (既に開いている場合は前面に出す)
        /// </summary>
        [RelayCommand]
        private void OpenRenameWindow() => _windowService.ShowRenameWindow();


        /// <summary>
        /// リネームウィンドウでファイル名が変わったときに、開いているフォルダーであれば画像の一覧を読み直す
        /// </summary>
        /// <param name="folderPath">リネームしたフォルダーのパス</param>
        private void OnFolderRenamed(string folderPath)
        {
            _ = ReloadIfCurrentFolderAsync(folderPath);
        }
        #endregion リネーム

        #region 表示
        #region メタデータ
        public partial class MetaDataProperty : ObservableObject
        {
            /// <summary>
            /// メタデータ表示部の表示/非表示
            /// </summary>
            [ObservableProperty]
            public partial bool IsMetadataVisible { get; set; } = false;

            /// <summary>
            /// 選択中画像のファイル名
            /// </summary>
            [ObservableProperty]
            public partial string MetaFileName { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像の幅 (px)
            /// </summary>
            [ObservableProperty]
            public partial string MetaWidth { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像の高さ (px)
            /// </summary>
            [ObservableProperty]
            public partial string MetaHeight { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像のファイルサイズ
            /// </summary>
            [ObservableProperty]
            public partial string MetaFileSize { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像の撮影日時
            /// </summary>
            [ObservableProperty]
            public partial string MetaDateTaken { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像のカメラ (メーカー + モデル)
            /// </summary>
            [ObservableProperty]
            public partial string MetaCamera { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像のレンズモデル
            /// </summary>
            [ObservableProperty]
            public partial string MetaLensModel { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像のISO感度
            /// </summary>
            [ObservableProperty]
            public partial string MetaIso { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像のシャッタースピード
            /// </summary>
            [ObservableProperty]
            public partial string MetaExposure { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像のF値
            /// </summary>
            [ObservableProperty]
            public partial string MetaFNumber { get; set; } = Placeholder;

            /// <summary>
            /// 選択中画像の焦点距離
            /// </summary>
            [ObservableProperty]
            public partial string MetaFocalLength { get; set; } = Placeholder;
        }


        /// <summary>
        /// 選択中画像のファイルサイズ
        /// </summary>
        [ObservableProperty]
        public partial MetaDataProperty MetaDataProperties { get; set; } = new();


        /// <summary>
        /// StorageFile から画像メタデータを読み込んで表示用プロパティに設定する
        /// </summary>
        /// <param name="file">メタデータを取得する画像ファイル</param>
        private async Task LoadMetadataAsync(StorageFile file)
        {
            // ファイル名・ファイルサイズ
            MetaDataProperties.MetaFileName = file.Name;
            BasicProperties basicProps = await file.GetBasicPropertiesAsync();
            MetaDataProperties.MetaFileSize = FormatSize(basicProps.Size);

            // 撮影日時・カメラ・画像サイズ (ImageProperties から取得)
            ImageProperties imgProps = await file.Properties.GetImagePropertiesAsync();

            // 撮影日時が未設定の場合は "-" を表示する
            if (imgProps.DateTaken.Offset != default)
            {
                MetaDataProperties.MetaDateTaken = imgProps.DateTaken.ToString(DateTakenFormat);
            }
            else
            {
                MetaDataProperties.MetaDateTaken = Placeholder;
            }

            // メーカー名とモデル名を結合して表示する
            string maker = imgProps.CameraManufacturer ?? "";
            string model = imgProps.CameraModel ?? "";
            if (string.IsNullOrEmpty(maker) && string.IsNullOrEmpty(model))
            {
                MetaDataProperties.MetaCamera = Placeholder;
            }
            else
            {
                MetaDataProperties.MetaCamera = $"{maker} {model}".Trim();
            }

            MetaDataProperties.MetaWidth = imgProps.Width > 0 ? imgProps.Width.ToString() : Placeholder;
            MetaDataProperties.MetaHeight = imgProps.Height > 0 ? imgProps.Height.ToString() : Placeholder;

            // ISO・露光時間・F値・焦点距離・レンズモデル は ImageProperties に無いためシステムプロパティから取得する
            IDictionary<string, object> extra = await file.Properties.RetrievePropertiesAsync(
                (string[])[IsoSpeedKey, ExposureTimeKey, FNumberKey, FocalLengthKey, LensModelKey]
            );

            // ISO感度
            if (extra.TryGetValue(IsoSpeedKey, out object? isoObj) && isoObj is ushort iso && iso > 0)
            {
                MetaDataProperties.MetaIso = iso.ToString();
            }
            else
            {
                MetaDataProperties.MetaIso = Placeholder;
            }

            // シャッタースピード (1秒未満は 1/N 秒の形式で表示する)
            if (extra.TryGetValue(ExposureTimeKey, out object? expObj) && expObj is double exp && exp > 0)
            {
                MetaDataProperties.MetaExposure
                    = exp < 1 ? $"1/{Math.Round(1 / exp)} 秒" : $"{exp.ToString(DecimalFormat)} 秒";
            }
            else
            {
                MetaDataProperties.MetaExposure = Placeholder;
            }

            // F値
            if (extra.TryGetValue(FNumberKey, out object? fnObj) && fnObj is double fn && fn > 0)
            {
                MetaDataProperties.MetaFNumber = $"F{fn.ToString(DecimalFormat)}";
            }
            else
            {
                MetaDataProperties.MetaFNumber = Placeholder;
            }

            // 焦点距離 (mm単位で表示する)
            if (extra.TryGetValue(FocalLengthKey, out object? flObj) && flObj is double fl && fl > 0)
            {
                MetaDataProperties.MetaFocalLength = $"{fl.ToString(DecimalFormat)} mm";
            }
            else
            {
                MetaDataProperties.MetaFocalLength = Placeholder;
            }

            // レンズモデル
            if (extra.TryGetValue(LensModelKey, out object? lmObj) && lmObj is string lm)
            {
                MetaDataProperties.MetaLensModel = lm;
            }
            else
            {
                MetaDataProperties.MetaLensModel = Placeholder;
            }
        }


        /// <summary>
        /// メタデータの表示をすべて未取得の状態 ("-") に戻す (表示/非表示の設定は変えない)
        /// </summary>
        private void ClearMetadata()
        {
            MetaDataProperties.MetaFileName = Placeholder;
            MetaDataProperties.MetaWidth = Placeholder;
            MetaDataProperties.MetaHeight = Placeholder;
            MetaDataProperties.MetaFileSize = Placeholder;
            MetaDataProperties.MetaDateTaken = Placeholder;
            MetaDataProperties.MetaCamera = Placeholder;
            MetaDataProperties.MetaLensModel = Placeholder;
            MetaDataProperties.MetaIso = Placeholder;
            MetaDataProperties.MetaExposure = Placeholder;
            MetaDataProperties.MetaFNumber = Placeholder;
            MetaDataProperties.MetaFocalLength = Placeholder;
        }


        /// <summary>
        /// バイト数を B / KB / MB の表示用文字列に変換する
        /// </summary>
        /// <param name="bytes">ファイルサイズ (バイト)</param>
        /// <returns>整形後の文字列</returns>
        private static string FormatSize(ulong bytes) => bytes switch
        {
            >= BytesPerMb => $"{(bytes / (double)BytesPerMb).ToString(FileSizeFormat)} {SizeUnitMb}",
            >= BytesPerKb => $"{(bytes / (double)BytesPerKb).ToString(FileSizeFormat)} {SizeUnitKb}",
            _             => $"{bytes} {SizeUnitByte}",
        };


        /// <summary>
        /// メタデータの表示/非表示を切り替える
        /// </summary>
        [RelayCommand]
        private void ToggleMetadata() => MetaDataProperties.IsMetadataVisible = !MetaDataProperties.IsMetadataVisible;
        #endregion メタデータ
        #endregion 表示

        #region 比較
        /// <summary>
        /// 現在開いているフォルダー (開いている場合は JPG のフォルダーとして優先して使う)
        /// </summary>
        private StorageFolder? _currentFolder;

        /// <summary>
        /// 比較先(JPG)として選択されたフォルダー
        /// </summary>
        private StorageFolder? _compareJpgFolder;

        /// <summary>
        /// 比較先(ARW)として選択されたフォルダー
        /// </summary>
        private StorageFolder? _compareArwFolder;

        /// <summary>
        /// 比較先フォルダー表示部の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsCompareVisible { get; set; } = true;

        /// <summary>
        /// フッターに表示する比較先(JPG)のパス
        /// </summary>
        [ObservableProperty]
        public partial string CompareJpgPath { get; set; } = UnselectedText;

        /// <summary>
        /// フッターに表示する比較先(ARW)のパス
        /// </summary>
        [ObservableProperty]
        public partial string CompareArwPath { get; set; } = UnselectedText;


        /// <summary>
        /// ヘッダーメニューの「比較先(jpg)を選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickCompareJpgFolderAsync()
        {
            StorageFolder? folder = await PickCompareFolderAsync();
            if (folder is null)
            {
                return;
            }

            _compareJpgFolder = folder;
            UpdateComparePaths();

            // 現在開いているフォルダーがある場合は、差分削除でそちらが優先される
            if (_currentFolder is not null)
            {
                await ShowDialogAsync(
                    "比較先(jpg)を選択",
                    "現在開いているフォルダーがあるため、差分削除では現在開いているフォルダーがJPGのフォルダーとして優先されます。",
                    null
                );
            }
        }


        /// <summary>
        /// ヘッダーメニューの「比較先(arw)を選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickCompareArwFolderAsync()
        {
            StorageFolder? folder = await PickCompareFolderAsync();
            if (folder is null)
            {
                return;
            }

            _compareArwFolder = folder;
            UpdateComparePaths();
        }


        /// <summary>
        /// ヘッダーメニューの「差分削除」が押されたときのコマンド
        /// JPG フォルダーと ARW フォルダーのファイル名を比較し、
        /// 同名の JPG が無い ARW を、ARW フォルダー内の delete フォルダーへ移動する (ファイル自体は削除しない)
        /// </summary>
        [RelayCommand]
        private async Task DeleteDiffAsync()
        {
            // 現在開いているフォルダーがある場合は、それを JPG のフォルダーとして使う
            StorageFolder? jpgFolder = _currentFolder ?? _compareJpgFolder;
            if (jpgFolder is null)
            {
                await ShowDialogAsync(
                    DiffDeleteTitle,
                    "JPGのフォルダーを開くか、「比較先(jpg)を選択」で選択してください。",
                    null
                );
                return;
            }

            if (_compareArwFolder is null)
            {
                await ShowDialogAsync(
                    DiffDeleteTitle,
                    "「比較先(arw)を選択」でARWのフォルダーを選択してください。",
                    null
                );
                return;
            }

            // それぞれのフォルダーからファイルを取得する
            List<StorageFile> jpgFiles = await GetFilesByExtensionAsync(jpgFolder, JpgExtension, JpegExtension);
            List<StorageFile> arwFiles = await GetFilesByExtensionAsync(_compareArwFolder, ArwExtension);

            // JPG が1件も無い場合は、全 ARW が差分になってしまうため中止する
            if (jpgFiles.Count == 0)
            {
                await ShowDialogAsync(
                    DiffDeleteTitle,
                    "JPGフォルダーにJPGファイルがありません。処理を中止しました。",
                    null
                );
                return;
            }

            // JPG のファイル名 (拡張子なし) を、大文字小文字を区別せずに比較できるよう集める
            HashSet<string> jpgNames = new(StringComparer.OrdinalIgnoreCase);
            foreach (StorageFile file in jpgFiles)
            {
                jpgNames.Add(Path.GetFileNameWithoutExtension(file.Name));
            }

            // 同名の JPG が無い ARW を差分とする
            List<StorageFile> diffFiles = [];
            foreach (StorageFile file in arwFiles)
            {
                if (!jpgNames.Contains(Path.GetFileNameWithoutExtension(file.Name)))
                {
                    diffFiles.Add(file);
                }
            }

            // 差分が無い場合は何もしない
            if (diffFiles.Count == 0)
            {
                await ShowDialogAsync(DiffDeleteTitle, "差分のARWファイルはありません。", null);
                return;
            }

            // 移動前に件数を確認する
            bool isConfirmed = await ShowDialogAsync(
                DiffDeleteTitle,
                $"JPG: {jpgFiles.Count} 件 / ARW: {arwFiles.Count} 件\n"
                + $"JPGが存在しないARWファイル {diffFiles.Count} 件を、\n"
                + $"{Path.Combine(_compareArwFolder.Path, DeleteFolderName)} に移動します。よろしいですか？",
                "移動する"
            );
            if (!isConfirmed)
            {
                return;
            }

            // delete フォルダーを作成 (既にあればそのまま開く) して、差分を移動する
            StorageFolder deleteFolder = await _compareArwFolder.CreateFolderAsync(
                DeleteFolderName, CreationCollisionOption.OpenIfExists
            );

            int movedCount = 0;
            int failedCount = 0;
            foreach (StorageFile file in diffFiles)
            {
                try
                {
                    // 同名ファイルが既にある場合は連番を付けて移動する
                    await file.MoveAsync(deleteFolder, file.Name, NameCollisionOption.GenerateUniqueName);
                    movedCount++;
                }
                catch (Exception)
                {
                    // 使用中などで移動できなかったファイルは件数だけ数えて続行する
                    failedCount++;
                }
            }

            await ShowDialogAsync(DiffDeleteTitle, $"{movedCount} 件移動しました。(失敗: {failedCount} 件)", null);
        }


        /// <summary>
        /// 比較先フォルダー表示部の表示/非表示を切り替える
        /// </summary>
        [RelayCommand]
        private void ToggleCompare() => IsCompareVisible = !IsCompareVisible;


        /// <summary>
        /// フッターに表示する比較先のパスを現在の状態に合わせて更新する
        /// </summary>
        private void UpdateComparePaths()
        {
            // JPG は現在開いているフォルダーを優先する
            StorageFolder? jpgFolder = _currentFolder ?? _compareJpgFolder;
            CompareJpgPath = jpgFolder is null ? UnselectedText : jpgFolder.Path;
            CompareArwPath = _compareArwFolder is null ? UnselectedText : _compareArwFolder.Path;
        }


        /// <summary>
        /// 比較先フォルダーを選択するダイアログを表示する
        /// </summary>
        /// <returns>選択されたフォルダー (キャンセル時は null)</returns>
        private static async Task<StorageFolder?> PickCompareFolderAsync()
        {
            FolderPicker picker = new();
            picker.FileTypeFilter.Add(FolderPickerFilterAll);

            // 初期表示位置をピクチャーライブラリにする
            picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;

            // WinUI 3 では InitializeWithWindow が必要
            WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);

            return await picker.PickSingleFolderAsync();
        }


        /// <summary>
        /// フォルダー直下のファイルのうち、指定した拡張子のものを取得する (大文字小文字は区別しない)
        /// </summary>
        /// <param name="folder">対象フォルダー</param>
        /// <param name="extensions">対象の拡張子 (例: ".jpg")</param>
        /// <returns>該当するファイルの一覧</returns>
        private static async Task<List<StorageFile>> GetFilesByExtensionAsync(
            StorageFolder folder,
            params string[] extensions
        )
        {
            List<StorageFile> result = [];
            IReadOnlyList<StorageFile> files = await folder.GetFilesAsync();
            foreach (StorageFile file in files)
            {
                string extension = Path.GetExtension(file.Name);
                foreach (string target in extensions)
                {
                    if (extension.Equals(target, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(file);
                        break;
                    }
                }
            }

            return result;
        }


        /// <summary>
        /// メッセージダイアログを表示する
        /// </summary>
        /// <param name="title">ダイアログのタイトル</param>
        /// <param name="message">表示するメッセージ</param>
        /// <param name="primaryText">実行ボタンの文言 (確認不要な場合は null)</param>
        /// <returns>実行ボタンが押された場合は true</returns>
        private static async Task<bool> ShowDialogAsync(string title, string message, string? primaryText)
        {
            ContentDialog dialog = new()
            {
                Title = title,
                Content = message,
                CloseButtonText = primaryText is null ? CloseButtonLabel : CancelButtonLabel,
                XamlRoot = App.Window.Content.XamlRoot,
            };

            // 確認ダイアログの場合は実行ボタンを追加し、誤操作を防ぐため既定をキャンセルにする
            if (primaryText is not null)
            {
                dialog.PrimaryButtonText = primaryText;
                dialog.DefaultButton = ContentDialogButton.Close;
            }

            ContentDialogResult result = await dialog.ShowAsync();
            return result == ContentDialogResult.Primary;
        }
        #endregion 比較
        #endregion ヘッダー

        #region 画像表示
        /// <summary>
        /// 読み込み済みの画像ファイル一覧 (内部管理)
        /// </summary>
        private readonly List<StorageFile> _files = [];

        /// <summary>
        /// フォルダーを読み込み中か (読み込み中は削除を受け付けない)
        /// </summary>
        private bool _isLoading = false;

        /// <summary>
        /// 画像を delete フォルダーへ移動中か (移動中は次の削除を受け付けない)
        /// </summary>
        private bool _isDeleting = false;

        /// <summary>
        /// 読み込み処理を中止するためのトークン元 (フォルダーを切り替えたときに前回分を中止する)
        /// </summary>
        private CancellationTokenSource? _loadCts;

        /// <summary>
        /// 表示中の画像の _files 内インデックス (未選択時は -1)
        /// </summary>
        private int _currentIndex = NoSelectionIndex;

        /// <summary>
        /// 中央ペインに表示する画像ソース
        /// </summary>
        [ObservableProperty]
        public partial BitmapImage? ImageSource { get; set; }


        /// <summary>
        /// 画像の読み込みに失敗したときのエラーメッセージ (読み込めている間は空)
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsImageError))]
        public partial string ImageErrorText { get; set; } = string.Empty;

        /// <summary>
        /// 画像の読み込みに失敗しているか (true の間は、画像の代わりにエラーを表示する)
        /// </summary>
        public bool IsImageError => !string.IsNullOrEmpty(ImageErrorText);


        /// <summary>
        /// StorageFile から BitmapImage を生成して ImageSource に設定する
        /// 読み込みに失敗した場合 (ファイルの破損・未対応の形式など) は、画像を消してエラーメッセージを設定する
        /// </summary>
        /// <param name="file">表示する画像ファイル</param>
        private async Task LoadImageAsync(StorageFile file)
        {
            BitmapImage bitmap = new();
            bool isLoaded;
            try
            {
                using IRandomAccessStreamWithContentType stream = await file.OpenReadAsync();
                await bitmap.SetSourceAsync(stream);
                isLoaded = true;
            }
            catch (Exception)
            {
                isLoaded = false;
            }

            // 読み込み中に別の画像・フォルダーへ切り替わっていた場合は反映しない
            if (!IsCurrentFile(file))
            {
                return;
            }

            if (isLoaded)
            {
                ImageSource = bitmap;
                ImageErrorText = string.Empty;
            }
            else
            {
                // 前の画像が残ったままにならないよう画像を消し、どのファイルが読めなかったかを表示する
                ImageSource = null;
                ImageErrorText = $"{ImageLoadFailedText}\n{file.Name}";
            }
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

            // 画像の読み込み中に切り替わっていた場合は、メタデータも更新しない
            if (!IsCurrentFile(file))
            {
                return;
            }

            // メタデータを取得できなかった場合も、前の画像の情報が残らないよう未取得の状態に戻す
            try
            {
                await LoadMetadataAsync(file);
            }
            catch (Exception)
            {
                ClearMetadata();
                MetaDataProperties.MetaFileName = file.Name;
            }
        }


        /// <summary>
        /// 指定ファイルが、現在選択中の画像かどうかを返す
        /// </summary>
        /// <param name="file">確認するファイル</param>
        /// <returns>現在選択中の画像であれば true</returns>
        private bool IsCurrentFile(StorageFile file)
        {
            return _currentIndex != NoSelectionIndex
                && _currentIndex < _files.Count
                && _files[_currentIndex] == file;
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
        /// 現在選択中の画像を、開いているフォルダー内の delete フォルダーへ移動してリストを更新する
        /// （Deleteキー / メニュー）
        /// ゴミ箱には送らず、delete フォルダーに残るため、後から元に戻せる
        /// </summary>
        public async Task DeleteSelectedAsync()
        {
            // 読み込み中は、取得済みの位置がずれるため削除を受け付けない
            // 移動中に再度呼ばれた場合も、同じ画像を二重に処理しないよう受け付けない
            if (_isLoading || _isDeleting)
            {
                return;
            }

            // フォルダーを開いていない場合や、画像が選択されていない場合は何もしない
            if (_currentFolder is null || _currentIndex < 0 || _currentIndex >= _files.Count)
            {
                return;
            }

            StorageFile target = _files[_currentIndex];

            // 削除後に表示する画像のインデックスを決める (末尾を削除した場合は1つ前)
            int nextIndex = NoSelectionIndex;
            if (_files.Count > 1)
            {
                nextIndex = Math.Min(_currentIndex, _files.Count - 2);
            }

            // 開いているフォルダー内の delete フォルダー (既にあればそのまま使う) へ移動する
            // 同名ファイルが既にある場合は、連番を付けて移動する (上書きしない)
            _isDeleting = true;
            try
            {
                StorageFolder deleteFolder = await _currentFolder.CreateFolderAsync(
                    DeleteFolderName, CreationCollisionOption.OpenIfExists
                );
                await target.MoveAsync(deleteFolder, target.Name, NameCollisionOption.GenerateUniqueName);
            }
            catch (Exception)
            {
                // フォルダーの作成や移動に失敗した場合 (使用中・書き込み禁止など) は、一覧を変えずに知らせる
                await ShowDialogAsync(DeleteImageTitle, DeleteFailedText, null);
                return;
            }
            finally
            {
                _isDeleting = false;
            }

            _files.RemoveAt(_currentIndex);

            if (nextIndex != NoSelectionIndex)
            {
                // 残りの画像がある場合は次の画像を表示する
                await SelectFileAtAsync(nextIndex);
            }
            else
            {
                // 画像が無くなった場合は表示をクリアする
                _currentIndex = NoSelectionIndex;
                ImageSource = null;
                ImageErrorText = string.Empty;
                ImagePath = NoImageText;
                ClearMetadata();
            }
        }


        /// <summary>
        /// メニューから削除を呼び出す RelayCommand ラッパー
        /// </summary>
        [RelayCommand]
        private async Task DeleteAsync() => await DeleteSelectedAsync();
        #endregion 画像表示

        #region 拡大表示
        /// <summary>
        /// 拡大・縮小の操作を、画像表示部 (MainPanelControl) に依頼するイベント
        /// 倍率やスクロール位置は画面だけの状態なので、ViewModel では持たずに画像表示部へ任せる
        /// </summary>
        public event Action<ZoomAction>? ZoomRequested;


        /// <summary>
        /// 「表示」メニュー・フッターの「拡大」、Ctrl++ のコマンド
        /// </summary>
        [RelayCommand]
        private void ZoomIn() => ZoomRequested?.Invoke(ZoomAction.ZoomIn);


        /// <summary>
        /// 「表示」メニュー・フッターの「縮小」、Ctrl+- のコマンド
        /// </summary>
        [RelayCommand]
        private void ZoomOut() => ZoomRequested?.Invoke(ZoomAction.ZoomOut);


        /// <summary>
        /// 「表示」メニュー・フッターの「ウィンドウに合わせる」、Ctrl+0 のコマンド
        /// </summary>
        [RelayCommand]
        private void ResetZoom() => ZoomRequested?.Invoke(ZoomAction.Reset);
        #endregion 拡大表示

        #region フッター
        /// <summary>
        /// 現在開いているフォルダーのパス
        /// </summary>
        [ObservableProperty]
        public partial string FolderPath { get; set; } = NoFolderText;

        /// <summary>
        /// 現在選択中の画像のパス
        /// </summary>
        [ObservableProperty]
        public partial string ImagePath { get; set; } = NoImageText;

        /// <summary>
        /// フォルダーの読み込みが完了しているか (完了するとフッターのフォルダーアイコンが緑になる)
        /// </summary>
        [ObservableProperty]
        public partial bool IsFolderLoaded { get; set; } = false;


        /// <summary>
        /// フッターのフォルダーパスが押されたときのコマンド
        /// 現在開いているフォルダーをエクスプローラーで開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenFolderInExplorer))]
        private async Task OpenFolderInExplorerAsync()
        {
            if (_currentFolder is null)
            {
                return;
            }

            // フォルダーが移動・削除されていると開けないため、失敗した場合はダイアログで知らせる
            bool isLaunched;
            try
            {
                isLaunched = await Launcher.LaunchFolderAsync(_currentFolder);
            }
            catch (Exception)
            {
                isLaunched = false;
            }

            if (!isLaunched)
            {
                await ShowDialogAsync(OpenInExplorerTitle, OpenFolderFailedText, null);
            }
        }


        /// <summary>
        /// エクスプローラーで開けるか (フォルダーを開いている場合のみ)
        /// </summary>
        /// <returns>フォルダーを開いていれば true</returns>
        private bool CanOpenFolderInExplorer() => _currentFolder is not null;
        #endregion フッター
    }
}
