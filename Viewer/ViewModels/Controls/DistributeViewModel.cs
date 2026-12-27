/// <summary>
/// - DistributeViewModel.cs
/// - DistributeControlのViewModel
/// </summary>

using System.Collections.ObjectModel;
using System.ComponentModel;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Enums;

using Viewer.Helpers;

using Viewer.Models;

using Viewer.Services;

using static Viewer.Constants.DistributeConstants;
using static Viewer.Constants.FileConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.ViewModels.Controls
{
    /// <summary>
    /// 振り分け画面 (DistributeControl) のViewModel
    /// 指定したフォルダー直下の RAW と JPG を、そのフォルダーの中の RAW 用・JPG 用のフォルダーへ移動する
    /// RAW・JPG 以外のファイルと、サブフォルダー内のファイルは動かさない
    /// </summary>
    public partial class DistributeViewModel : ObservableObject
    {
        #region フォルダー
        /// <summary>
        /// フォルダー選択ダイアログの表示に使うウィンドウハンドル (貼り付け先の SubWindow から設定される)
        /// </summary>
        public nint WindowHandle { get; set; }

        /// <summary>
        /// 選択されたフォルダー (開いた直後は未選択)
        /// </summary>
        private StorageFolder? _folder;

        /// <summary>
        /// 選択されたフォルダーのパスの表示
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(OpenFolderInExplorerCommand))]
        public partial string FolderPath { get; set; } = UnselectedText;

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
        public DistributeViewModel(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }


        /// <summary>
        /// フォルダーを設定して、プレビューを更新する
        /// 振り分けウィンドウを開いたときに、設定のフォルダーを初期値として設定するために使う
        /// </summary>
        /// <param name="folder">振り分けるフォルダー (未選択にする場合は null)</param>
        public async Task SetFolderAsync(StorageFolder? folder)
        {
            _folder = folder;
            FolderPath = folder?.Path ?? UnselectedText;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// 「設定値に戻す」が押されたときのコマンド
        /// フォルダーを、現在の設定の振り分けのフォルダーに戻す (設定のフォルダーが無い場合は未選択にする)
        /// 移動先のフォルダー名は設定に無いため、変えない
        /// </summary>
        [RelayCommand]
        private async Task ResetToSettingsAsync()
        {
            StorageFolder? folder = await FolderHelper.GetFolderOrNullAsync(_settingsService.DistributeFolder);
            await SetFolderAsync(folder);
        }


        /// <summary>
        /// 「フォルダー」の「選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickFolderAsync()
        {
            StorageFolder? folder = await PickFolderDialogAsync();
            if (folder is null)
            {
                return;
            }

            _folder = folder;
            FolderPath = folder.Path;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// 「フォルダー」の「解除」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task ClearFolderAsync()
        {
            _folder = null;
            FolderPath = UnselectedText;
            ResultText = string.Empty;
            await RefreshAsync();
        }


        /// <summary>
        /// フォルダー選択ダイアログを表示する
        /// </summary>
        /// <returns>選択されたフォルダー (キャンセル時は null)</returns>
        private async Task<StorageFolder?> PickFolderDialogAsync()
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
        /// 「フォルダー」のパスが押されたときのコマンド
        /// 選択中のフォルダーをエクスプローラーで開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenFolderInExplorer))]
        private async Task OpenFolderInExplorerAsync()
        {
            if (_folder is null)
            {
                return;
            }

            // フォルダーが移動・削除されていると開けないため、失敗した場合は OpenFolderFailed で通知する
            bool isLaunched;
            try
            {
                isLaunched = await Launcher.LaunchFolderAsync(_folder);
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


        /// <summary>
        /// フォルダーをエクスプローラーで開けるか (フォルダーを選択している場合のみ)
        /// </summary>
        /// <returns>フォルダーを選択していれば true</returns>
        private bool CanOpenFolderInExplorer() => _folder is not null;
        #endregion フォルダー

        #region 移動先
        /// <summary>
        /// RAW の移動先のフォルダー名 (選択したフォルダーの中に作る。入力のたびにプレビューを更新する)
        /// </summary>
        [ObservableProperty]
        public partial string RawFolderName { get; set; } = DefaultRawFolderName;

        /// <summary>
        /// JPG の移動先のフォルダー名 (選択したフォルダーの中に作る。入力のたびにプレビューを更新する)
        /// </summary>
        [ObservableProperty]
        public partial string JpgFolderName { get; set; } = DefaultJpgFolderName;


        /// <summary>
        /// プロパティが変更されたときに、移動先のフォルダー名であればプレビューを更新する
        /// </summary>
        /// <param name="e">変更されたプロパティの情報</param>
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.PropertyName == nameof(RawFolderName) || e.PropertyName == nameof(JpgFolderName))
            {
                UpdatePreview();
            }
        }
        #endregion 移動先

        #region プレビュー
        /// <summary>
        /// 選択したフォルダー直下の、振り分けの対象のファイル (RAW・JPG)
        /// </summary>
        private readonly List<(string Path, DistributeKind Kind)> _targets = [];

        /// <summary>
        /// 選択したフォルダー直下のすべてのファイル名 (対象外のファイルを含む。大文字小文字を区別しない)
        /// 移動先のフォルダーと同じ名前のファイルがあると、フォルダーを作れないため、その判定に使う
        /// </summary>
        private readonly HashSet<string> _fileNames = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 選択したフォルダー直下の、振り分けの対象ではないファイルの件数
        /// </summary>
        private int _otherCount = 0;

        /// <summary>
        /// フォルダーの読み込みごとに増やす番号 (古い読み込みの結果で、新しい結果を上書きしないために使う)
        /// </summary>
        private int _refreshVersion = 0;

        /// <summary>
        /// 振り分けを実行中か
        /// </summary>
        private bool _isBusy = false;

        /// <summary>
        /// 移動するファイルと移動先の一覧 (プレビュー)
        /// </summary>
        public ObservableCollection<DistributeItem> PreviewItems { get; } = [];

        /// <summary>
        /// 件数または案内の表示
        /// </summary>
        [ObservableProperty]
        public partial string SummaryText { get; set; } = SelectFolderText;

        /// <summary>
        /// 「振り分け実行」を押せるか (移動するファイルがあり、エラーが無く、実行中でない場合)
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ExecuteDistributeCommand))]
        public partial bool CanDistribute { get; set; } = false;


        /// <summary>
        /// 「最新の状態に更新」が押されたとき、またはフォルダーを変えたときに、フォルダーを読み込み直してプレビューを更新する
        /// </summary>
        [RelayCommand]
        public async Task RefreshAsync()
        {
            int version = ++_refreshVersion;
            StorageFolder? folder = _folder;

            if (folder is null)
            {
                ClearFiles();
                UpdatePreview();
                return;
            }

            // ファイル数が多い場合に画面が止まらないよう、別スレッドで列挙する
            string folderPath = folder.Path;
            (List<(string Path, DistributeKind Kind)> Targets, List<string> FileNames, int OtherCount)? contents =
                await Task.Run(() => ReadFolder(folderPath));

            // 読み込み中に別のフォルダーを選んだ場合は、新しい方の結果を残す
            if (version != _refreshVersion)
            {
                return;
            }

            ClearFiles();
            if (contents is null)
            {
                SummaryText = FolderLoadFailedText;
                PreviewItems.Clear();
                CanDistribute = false;
                return;
            }

            _targets.AddRange(contents.Value.Targets);
            _fileNames.UnionWith(contents.Value.FileNames);
            _otherCount = contents.Value.OtherCount;
            UpdatePreview();
        }


        /// <summary>
        /// フォルダー直下のファイルを読み込み、RAW・JPG とそれ以外に分ける
        /// 隠しファイル・システムファイルと、アクセスできないファイルは対象にしない (サブフォルダーの中は見ない)
        /// </summary>
        /// <param name="folderPath">読み込むフォルダーのパス</param>
        /// <returns>
        /// 振り分けの対象のファイル (RAW・JPG)、すべてのファイル名、対象外のファイルの件数
        /// (フォルダーを読み込めない場合は null)
        /// </returns>
        private static (List<(string Path, DistributeKind Kind)> Targets, List<string> FileNames, int OtherCount)?
            ReadFolder(string folderPath)
        {
            try
            {
                EnumerationOptions options = new() { AttributesToSkip = SkippedFileAttributes };
                List<(string Path, DistributeKind Kind)> targets = [];
                List<string> fileNames = [];
                int otherCount = 0;
                foreach (string path in Directory.EnumerateFiles(folderPath, AllFilesPattern, options))
                {
                    fileNames.Add(Path.GetFileName(path));

                    DistributeKind? kind = GetKind(Path.GetExtension(path));
                    if (kind is DistributeKind found)
                    {
                        targets.Add((path, found));
                    }
                    else
                    {
                        otherCount++;
                    }
                }

                return (targets, fileNames, otherCount);
            }
            catch (Exception)
            {
                return null;
            }
        }


        /// <summary>
        /// 拡張子から、振り分けの対象のファイルの種類を求める (大文字小文字は区別しない)
        /// </summary>
        /// <param name="extension">拡張子 (例: ".jpg")</param>
        /// <returns>ファイルの種類 (RAW・JPG 以外の場合は null)</returns>
        private static DistributeKind? GetKind(string extension)
        {
            if (string.Equals(extension, JpgExtension, StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, JpegExtension, StringComparison.OrdinalIgnoreCase))
            {
                return DistributeKind.Jpg;
            }

            foreach (string raw in RawExtensions)
            {
                if (string.Equals(extension, raw, StringComparison.OrdinalIgnoreCase))
                {
                    return DistributeKind.Raw;
                }
            }

            return null;
        }


        /// <summary>
        /// 読み込んだファイルの情報を消す
        /// </summary>
        private void ClearFiles()
        {
            _targets.Clear();
            _fileNames.Clear();
            _otherCount = 0;
        }


        /// <summary>
        /// 読み込んだファイルと現在のフォルダー名から、移動先とその状態を計算してプレビューを更新する
        /// </summary>
        private void UpdatePreview()
        {
            PreviewItems.Clear();

            if (_folder is null)
            {
                SummaryText = SelectFolderText;
                CanDistribute = false;
                return;
            }

            // 移動先のフォルダー名の状態を判定する (RAW と JPG のどちらかが空・使えない文字・同じ名前・同名のファイルがある)
            string rawName = RawFolderName.Trim();
            string jpgName = JpgFolderName.Trim();
            string rawError = GetFolderNameError(rawName, jpgName);
            string jpgError = GetFolderNameError(jpgName, rawName);

            // 移動先に同じ名前のファイルが既にあるかを調べるため、移動先のフォルダーのファイル名を集める
            HashSet<string> rawExisting = GetExistingNames(rawName, rawError);
            HashSet<string> jpgExisting = GetExistingNames(jpgName, jpgError);

            List<(string Path, DistributeKind Kind)> sorted = [.. _targets];
            sorted.Sort((x, y) => string.Compare(
                Path.GetFileName(x.Path),
                Path.GetFileName(y.Path),
                StringComparison.OrdinalIgnoreCase
            ));

            int rawCount = 0;
            int jpgCount = 0;
            int errorCount = 0;
            foreach ((string path, DistributeKind kind) in sorted)
            {
                bool isRaw = kind == DistributeKind.Raw;
                string folderName = isRaw ? rawName : jpgName;
                string error = isRaw ? rawError : jpgError;
                HashSet<string> existing = isRaw ? rawExisting : jpgExisting;

                string status = StatusMove;
                if (!string.IsNullOrEmpty(error))
                {
                    status = error;
                    errorCount++;
                }
                else if (existing.Contains(Path.GetFileName(path)))
                {
                    status = StatusMoveRenamed;
                }

                if (isRaw)
                {
                    rawCount++;
                }
                else
                {
                    jpgCount++;
                }

                PreviewItems.Add(new DistributeItem(
                    path,
                    kind,
                    folderName,
                    string.Format(DestinationFormat, folderName),
                    status,
                    !string.IsNullOrEmpty(error)
                ));
            }

            SummaryText = string.Format(DistributeSummaryFormat, rawCount, jpgCount, _otherCount, errorCount);
            CanDistribute = !_isBusy && sorted.Count > 0 && errorCount == 0;
        }


        /// <summary>
        /// 移動先のフォルダー名の状態を判定する
        /// </summary>
        /// <param name="name">判定するフォルダー名 (前後の空白を除いたもの)</param>
        /// <param name="otherName">もう一方 (RAW なら JPG、JPG なら RAW) のフォルダー名</param>
        /// <returns>エラーの文言 (問題が無い場合は空文字)</returns>
        private string GetFolderNameError(string name, string otherName)
        {
            if (name.Length == 0)
            {
                return StatusNameEmpty;
            }

            // Windows ではフォルダー名の末尾に . を付けられない。. と .. は現在・親のフォルダーを指す
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.EndsWith('.'))
            {
                return StatusNameInvalid;
            }

            if (string.Equals(name, otherName, StringComparison.OrdinalIgnoreCase))
            {
                return StatusNameSame;
            }

            // 同じ名前のファイルがあると、その名前のフォルダーを作れない
            if (_fileNames.Contains(name))
            {
                return StatusNameConflict;
            }

            return string.Empty;
        }


        /// <summary>
        /// 移動先のフォルダーに既にあるファイル名を集める (フォルダーがまだ無い・読み込めない場合は空)
        /// </summary>
        /// <param name="folderName">移動先のフォルダー名</param>
        /// <param name="error">フォルダー名のエラー (エラーがある場合は調べない)</param>
        /// <returns>既にあるファイル名の集合 (大文字小文字を区別しない)</returns>
        private HashSet<string> GetExistingNames(string folderName, string error)
        {
            HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
            if (_folder is null || !string.IsNullOrEmpty(error))
            {
                return names;
            }

            try
            {
                string path = Path.Combine(_folder.Path, folderName);
                if (Directory.Exists(path))
                {
                    foreach (string file in Directory.EnumerateFiles(path))
                    {
                        names.Add(Path.GetFileName(file));
                    }
                }
            }
            catch (Exception)
            {
                // 移動先を読み込めない場合は、同名の判定ができないだけなので、空のままにする
            }

            return names;
        }
        #endregion プレビュー

        #region 実行
        /// <summary>
        /// 実行結果の表示
        /// </summary>
        [ObservableProperty]
        public partial string ResultText { get; set; } = string.Empty;


        /// <summary>
        /// 「振り分け実行」が押されたときのコマンド
        /// RAW と JPG を、それぞれの移動先のフォルダー (なければ作成) へ移動する
        /// 同じ名前のファイルが移動先にある場合は、連番を付けて移動する (上書きしない)
        /// 移動できなかったファイルは飛ばして続ける
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanDistribute))]
        private async Task ExecuteDistributeAsync()
        {
            StorageFolder? folder = _folder;
            if (folder is null || _isBusy)
            {
                return;
            }

            List<DistributeItem> targets = [];
            foreach (DistributeItem item in PreviewItems)
            {
                if (!item.IsError)
                {
                    targets.Add(item);
                }
            }

            if (targets.Count == 0)
            {
                return;
            }

            _isBusy = true;
            CanDistribute = false;
            ResultText = string.Empty;

            int movedCount = 0;
            int failedCount = 0;
            Dictionary<string, StorageFolder> destinations = new(StringComparer.OrdinalIgnoreCase);
            foreach (DistributeItem item in targets)
            {
                try
                {
                    // 移動先のフォルダーは、最初に必要になったときに作る (既にあればそのまま使う)
                    if (!destinations.TryGetValue(item.FolderName, out StorageFolder? destination))
                    {
                        destination = await folder.CreateFolderAsync(
                            item.FolderName, CreationCollisionOption.OpenIfExists
                        );
                        destinations[item.FolderName] = destination;
                    }

                    StorageFile file = await StorageFile.GetFileFromPathAsync(item.Path);
                    await file.MoveAsync(destination, file.Name, NameCollisionOption.GenerateUniqueName);
                    movedCount++;
                }
                catch (Exception)
                {
                    // 使用中・見つからない・書き込めないなどで移動できなかったファイルは、飛ばして続ける
                    failedCount++;
                }
            }

            _isBusy = false;
            ResultText = string.Format(DistributeResultFormat, movedCount, failedCount);

            // ディスクの状態を読み直して、プレビューを更新する
            await RefreshAsync();
        }
        #endregion 実行
    }
}
