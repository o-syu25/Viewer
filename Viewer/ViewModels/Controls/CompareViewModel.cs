/// <summary>
/// - CompareViewModel.cs
/// - CompareControlのViewModel
/// </summary>

using System.Collections.ObjectModel;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Helpers;

using Viewer.Services;

using static Viewer.Constants.CompareConstants;
using static Viewer.Constants.FileConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.ViewModels.Controls
{
    /// <summary>
    /// フォルダー比較画面 (CompareControl) のViewModel
    /// JPG フォルダーと RAW フォルダーのファイル名を比較し、同名の JPG が無い RAW を
    /// RAW フォルダー内の delete フォルダーへ移動する (ファイル自体は削除しない)
    /// </summary>
    public partial class CompareViewModel : ObservableObject
    {
        #region フォルダー
        /// <summary>
        /// フォルダー選択ダイアログの表示に使うウィンドウハンドル (貼り付け先の SubWindow から設定される)
        /// </summary>
        public nint WindowHandle { get; set; }

        /// <summary>
        /// 選択された JPG フォルダー
        /// </summary>
        private StorageFolder? _jpgFolder;

        /// <summary>
        /// 選択された RAW フォルダー
        /// </summary>
        private StorageFolder? _rawFolder;

        /// <summary>
        /// 選択中の JPG フォルダーのパス
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(OpenJpgFolderInExplorerCommand))]
        public partial string JpgFolderPath { get; set; } = UnselectedText;

        /// <summary>
        /// 選択中の RAW フォルダーのパス
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(OpenRawFolderInExplorerCommand))]
        public partial string RawFolderPath { get; set; } = UnselectedText;

        /// <summary>
        /// フォルダーをエクスプローラーで開けなかったときに通知するイベント (画面でダイアログを表示する)
        /// </summary>
        public event Action? OpenFolderFailed;

        /// <summary>
        /// 設定の保存・読み込みを行うサービス (「設定値に戻す」で使う)
        /// </summary>
        private readonly ISettingsService _settingsService;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス</param>
        public CompareViewModel(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }


        /// <summary>
        /// JPG フォルダーと RAW フォルダーを設定して、比較結果を更新する
        /// 比較ウィンドウを開いたときに、初期値 (メインウィンドウで開いているフォルダー、設定のフォルダー) を
        /// 設定するために使う
        /// </summary>
        /// <param name="jpgFolder">JPG フォルダー (未選択にする場合は null)</param>
        /// <param name="rawFolder">RAW フォルダー (未選択にする場合は null)</param>
        public async Task SetFoldersAsync(StorageFolder? jpgFolder, StorageFolder? rawFolder)
        {
            _jpgFolder = jpgFolder;
            JpgFolderPath = jpgFolder?.Path ?? UnselectedText;
            _rawFolder = rawFolder;
            RawFolderPath = rawFolder?.Path ?? UnselectedText;
            await RefreshAsync();
        }


        /// <summary>
        /// 「設定値に戻す」が押されたときのコマンド
        /// JPG フォルダー・RAW フォルダーを、現在の設定のフォルダーに戻す (設定のフォルダーが無い場合は未選択にする)
        /// </summary>
        [RelayCommand]
        private async Task ResetToSettingsAsync()
        {
            StorageFolder? jpgFolder = await FolderHelper.GetFolderOrNullAsync(_settingsService.JpgFolder);
            StorageFolder? rawFolder = await FolderHelper.GetFolderOrNullAsync(_settingsService.RawFolder);
            ResultText = string.Empty;
            await SetFoldersAsync(jpgFolder, rawFolder);
        }


        /// <summary>
        /// 「JPG フォルダー」の「選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickJpgFolderAsync()
        {
            StorageFolder? folder = await PickFolderAsync();
            if (folder is null)
            {
                return;
            }

            _jpgFolder = folder;
            JpgFolderPath = folder.Path;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// 「RAW フォルダー」の「選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickRawFolderAsync()
        {
            StorageFolder? folder = await PickFolderAsync();
            if (folder is null)
            {
                return;
            }

            _rawFolder = folder;
            RawFolderPath = folder.Path;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// 「JPG フォルダー」の「解除」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task ClearJpgFolderAsync()
        {
            _jpgFolder = null;
            JpgFolderPath = UnselectedText;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// 「RAW フォルダー」の「解除」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task ClearRawFolderAsync()
        {
            _rawFolder = null;
            RawFolderPath = UnselectedText;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// フォルダー選択ダイアログを表示する
        /// </summary>
        /// <returns>選択されたフォルダー (キャンセル時は null)</returns>
        private async Task<StorageFolder?> PickFolderAsync()
        {
            FolderPicker picker = new();
            picker.FileTypeFilter.Add(FolderPickerFilterAll);

            // 初期表示位置をピクチャーライブラリにする
            picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;

            // WinUI 3 では InitializeWithWindow が必要 (このウィンドウのハンドルを渡す)
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WindowHandle);

            return await picker.PickSingleFolderAsync();
        }


        /// <summary>
        /// 「JPG フォルダー」のパスが押されたときのコマンド
        /// 選択中の JPG フォルダーをエクスプローラーで開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenJpgFolderInExplorer))]
        private async Task OpenJpgFolderInExplorerAsync() => await OpenInExplorerAsync(_jpgFolder);


        /// <summary>
        /// 「RAW フォルダー」のパスが押されたときのコマンド
        /// 選択中の RAW フォルダーをエクスプローラーで開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenRawFolderInExplorer))]
        private async Task OpenRawFolderInExplorerAsync() => await OpenInExplorerAsync(_rawFolder);


        /// <summary>
        /// JPG フォルダーをエクスプローラーで開けるか (JPG フォルダーを選択している場合のみ)
        /// </summary>
        /// <returns>JPG フォルダーを選択していれば true</returns>
        private bool CanOpenJpgFolderInExplorer() => _jpgFolder is not null;


        /// <summary>
        /// RAW フォルダーをエクスプローラーで開けるか (RAW フォルダーを選択している場合のみ)
        /// </summary>
        /// <returns>RAW フォルダーを選択していれば true</returns>
        private bool CanOpenRawFolderInExplorer() => _rawFolder is not null;


        /// <summary>
        /// フォルダーをエクスプローラーで開く
        /// フォルダーが移動・削除されていると開けないため、失敗した場合は OpenFolderFailed で通知する
        /// </summary>
        /// <param name="folder">開くフォルダー (未選択の場合は null)</param>
        private async Task OpenInExplorerAsync(StorageFolder? folder)
        {
            if (folder is null)
            {
                return;
            }

            bool isLaunched;
            try
            {
                isLaunched = await Launcher.LaunchFolderAsync(folder);
            }
            catch (Exception)
            {
                isLaunched = false;
            }

            if (!isLaunched)
            {
                OpenFolderFailed?.Invoke();
            }
        }
        #endregion フォルダー

        #region 残す側
        /// <summary>
        /// 残す側のインデックス (0: JPG を残す (同名の JPG が無い RAW を移動する。既定) / 1: RAW を残す (同名の RAW が無い JPG を移動する))
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DiffHeaderText))]
        public partial int KeepSideIndex { get; set; } = KeepJpgIndex;

        /// <summary>
        /// JPG を残すか (false の場合は RAW を残す)
        /// </summary>
        private bool IsKeepJpg => KeepSideIndex != KeepRawIndex;

        /// <summary>
        /// 移動対象の一覧の見出し (移動する側に合わせて「RAW」「JPG」を切り替える)
        /// </summary>
        public string DiffHeaderText => IsKeepJpg ? RawDiffHeaderText : JpgDiffHeaderText;


        /// <summary>
        /// 残す側が変わったときに、比較し直す
        /// </summary>
        /// <param name="value">新しい残す側のインデックス</param>
        partial void OnKeepSideIndexChanged(int value)
        {
            ResultText = string.Empty;
            _ = RefreshAsync();
        }
        #endregion 残す側

        #region 比較結果
        /// <summary>
        /// 移動対象のファイル (JPG を残すときは同名の JPG が無い RAW、RAW を残すときは同名の RAW が無い JPG)
        /// </summary>
        private readonly List<StorageFile> _diffFiles = [];

        /// <summary>
        /// 移動対象のファイルがあるフォルダー (比較したときの残す側で決まる。移動先の delete フォルダーはこの中に作る)
        /// </summary>
        private StorageFolder? _diffFolder;

        /// <summary>
        /// 移動対象を比較したときに、JPG を残す側だったか (確認のメッセージに使う)
        /// </summary>
        private bool _isDiffKeepJpg = true;

        /// <summary>
        /// 比較結果の更新ごとに増やす番号 (古い更新の結果で、新しい結果を上書きしないために使う)
        /// </summary>
        private int _refreshVersion = 0;

        /// <summary>
        /// 差分削除を実行中か
        /// </summary>
        private bool _isBusy = false;

        /// <summary>
        /// 移動対象の RAW ファイル名の一覧 (プレビュー)
        /// </summary>
        public ObservableCollection<string> DiffFileNames { get; } = [];

        /// <summary>
        /// 件数・案内の表示
        /// </summary>
        [ObservableProperty]
        public partial string SummaryText { get; set; } = SelectFoldersText;

        /// <summary>
        /// 差分削除を実行できるか (両方のフォルダーが選択され、移動対象が1件以上あり、実行中でない)
        /// </summary>
        [ObservableProperty]
        public partial bool CanDeleteDiff { get; set; } = false;

        /// <summary>
        /// 差分削除の確認ダイアログに表示するメッセージ
        /// </summary>
        public string ConfirmMessage => string.Format(
            _isDiffKeepJpg ? ConfirmMessageFormat : JpgConfirmMessageFormat,
            _diffFiles.Count,
            Path.Combine(_diffFolder?.Path ?? string.Empty, DeleteFolderName)
        );


        /// <summary>
        /// 「最新の状態に更新」が押されたとき、またはフォルダーを変えたときに、比較結果を更新する
        /// それぞれのフォルダーの実際のファイル一覧を取得して比較する (大文字小文字は区別しない)
        /// </summary>
        [RelayCommand]
        public async Task RefreshAsync()
        {
            int version = ++_refreshVersion;
            bool isKeepJpg = IsKeepJpg;
            StorageFolder? jpgFolder = _jpgFolder;
            StorageFolder? rawFolder = _rawFolder;

            List<StorageFile> diffFiles = [];
            string summary;
            if (jpgFolder is null || rawFolder is null)
            {
                summary = SelectFoldersText;
            }
            else
            {
                summary = await CompareAsync(jpgFolder, rawFolder, isKeepJpg, diffFiles);
            }

            // 比較中に別の更新が始まっていた場合は、新しい方の結果を残す
            if (version != _refreshVersion)
            {
                return;
            }

            // 移動先の delete フォルダーは、移動するファイルがある側のフォルダーの中に作る
            _isDiffKeepJpg = isKeepJpg;
            _diffFolder = isKeepJpg ? rawFolder : jpgFolder;
            _diffFiles.Clear();
            _diffFiles.AddRange(diffFiles);
            DiffFileNames.Clear();
            foreach (StorageFile file in diffFiles)
            {
                DiffFileNames.Add(file.Name);
            }

            SummaryText = summary;
            CanDeleteDiff = !_isBusy && _diffFiles.Count > 0;
        }


        /// <summary>
        /// JPG フォルダーと RAW フォルダーを比較し、移動対象を集める
        /// JPG を残すときは同名の JPG が無い RAW、RAW を残すときは同名の RAW が無い JPG を移動対象にする
        /// </summary>
        /// <param name="jpgFolder">JPG フォルダー</param>
        /// <param name="rawFolder">RAW フォルダー</param>
        /// <param name="isKeepJpg">JPG を残すか (false の場合は RAW を残す)</param>
        /// <param name="diffFiles">移動対象のファイルを追加するリスト</param>
        /// <returns>件数・案内の表示</returns>
        private static async Task<string> CompareAsync(
            StorageFolder jpgFolder,
            StorageFolder rawFolder,
            bool isKeepJpg,
            List<StorageFile> diffFiles
        )
        {
            List<StorageFile> jpgFiles;
            List<StorageFile> rawFiles;
            try
            {
                jpgFiles = await GetFilesByExtensionAsync(jpgFolder, JpgExtension, JpegExtension);
                rawFiles = await GetFilesByExtensionAsync(rawFolder, RawExtensions);
            }
            catch (Exception)
            {
                return CompareLoadFailedText;
            }

            // 残す側のファイルが1件も無い場合は、もう一方がすべて差分になってしまうため対象にしない
            List<StorageFile> keptFiles = isKeepJpg ? jpgFiles : rawFiles;
            List<StorageFile> targetFiles = isKeepJpg ? rawFiles : jpgFiles;
            if (keptFiles.Count == 0)
            {
                return isKeepJpg ? NoJpgFilesText : NoRawFilesText;
            }

            // 残す側のファイル名 (拡張子なし) を、大文字小文字を区別せずに比較できるよう集める
            HashSet<string> keptNames = new(StringComparer.OrdinalIgnoreCase);
            foreach (StorageFile file in keptFiles)
            {
                keptNames.Add(Path.GetFileNameWithoutExtension(file.Name));
            }

            // 残す側に同名のファイルが無いものを差分とする (名前順に並べる)
            foreach (StorageFile file in targetFiles)
            {
                if (!keptNames.Contains(Path.GetFileNameWithoutExtension(file.Name)))
                {
                    diffFiles.Add(file);
                }
            }

            diffFiles.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase));

            string counts = string.Format(FileCountsFormat, jpgFiles.Count, rawFiles.Count);
            if (diffFiles.Count == 0)
            {
                return string.Format(NoDiffSummaryFormat, counts, isKeepJpg ? NoDiffText : NoJpgDiffText);
            }

            return string.Format(DiffSummaryFormat, counts, diffFiles.Count);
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
        #endregion 比較結果

        #region 実行
        /// <summary>
        /// 実行結果のメッセージ
        /// </summary>
        [ObservableProperty]
        public partial string ResultText { get; set; } = string.Empty;


        /// <summary>
        /// 移動対象のファイルを、そのファイルがあるフォルダー内の delete フォルダーへ移動する
        /// (JPG を残すときは RAW フォルダー内、RAW を残すときは JPG フォルダー内)
        /// 確認は画面 (CompareControl) で行ってから呼ぶ。移動後は比較結果を更新する
        /// </summary>
        public async Task DeleteDiffAsync()
        {
            StorageFolder? diffFolder = _diffFolder;
            if (_isBusy || diffFolder is null || _diffFiles.Count == 0)
            {
                return;
            }

            _isBusy = true;
            CanDeleteDiff = false;
            ResultText = string.Empty;

            List<StorageFile> targets = [.. _diffFiles];
            int movedCount = 0;
            int failedCount = 0;
            try
            {
                // delete フォルダーを作成 (既にあればそのまま開く) して、差分を移動する
                StorageFolder deleteFolder = await diffFolder.CreateFolderAsync(
                    DeleteFolderName, CreationCollisionOption.OpenIfExists
                );

                foreach (StorageFile file in targets)
                {
                    try
                    {
                        // 同名ファイルが既にある場合は連番を付けて移動する (上書きしない)
                        await file.MoveAsync(deleteFolder, file.Name, NameCollisionOption.GenerateUniqueName);
                        movedCount++;
                    }
                    catch (Exception)
                    {
                        // 使用中などで移動できなかったファイルは件数だけ数えて続行する
                        failedCount++;
                    }
                }
            }
            catch (Exception)
            {
                // delete フォルダーを作成できなかった場合は、残りをすべて失敗として数える
                failedCount = targets.Count - movedCount;
            }
            finally
            {
                _isBusy = false;
            }

            ResultText = string.Format(MoveResultFormat, movedCount, failedCount);
            await RefreshAsync();
        }
        #endregion 実行
    }
}
