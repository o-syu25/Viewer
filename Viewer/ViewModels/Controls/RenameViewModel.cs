/// <summary>
/// - RenameViewModel.cs
/// - RenameControlのViewModel
/// </summary>

using System.Collections.ObjectModel;
using System.ComponentModel;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Helpers;

using Viewer.Models;

using Viewer.Services;

using static Viewer.Constants.FileConstants;
using static Viewer.Constants.RenameConstants;
using static Viewer.Constants.UiConstants;


namespace Viewer.ViewModels.Controls
{
    /// <summary>
    /// リネーム画面 (RenameControl) のViewModel
    /// JPG フォルダーと RAW フォルダーのファイル名を「置き換え」または「任意の文字列 + 連番」で一括変更する
    /// 片方のフォルダーだけを選択した場合はそのフォルダーだけを、両方選択した場合は両方を同じ規則で変更する
    /// </summary>
    public partial class RenameViewModel : ObservableObject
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
        /// JPG フォルダーのリネーム対象 (.jpg / .jpeg)
        /// </summary>
        private readonly List<StorageFile> _jpgFiles = [];

        /// <summary>
        /// RAW フォルダーのリネーム対象 (RawExtensions の拡張子のファイル)
        /// </summary>
        private readonly List<StorageFile> _rawFiles = [];

        /// <summary>
        /// 選択したフォルダー内に存在するすべてのファイルのパス (対象外のファイルを含む。大文字小文字を区別しない)
        /// </summary>
        private readonly HashSet<string> _existingPaths = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// リネームを実行中か
        /// </summary>
        private bool _isBusy = false;

        /// <summary>
        /// フォルダーの読み込みごとに増やす番号 (続けてフォルダーを選んだときに、古い読み込みの結果で上書きしないために使う)
        /// </summary>
        private int _loadVersion = 0;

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
        public RenameViewModel(ISettingsService settingsService)
        {
            _settingsService = settingsService;
            UpdatePreview();
        }


        /// <summary>
        /// JPG フォルダーと RAW フォルダーを設定して、プレビューを更新する
        /// リネームウィンドウを開いたときに、初期値 (メインウィンドウで開いているフォルダー、設定のフォルダー) を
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
            ResultText = string.Empty;
            await LoadFoldersAsync();
        }


        /// <summary>
        /// 入力欄の初期値を、設定のデフォルト文字列にする
        /// リネームウィンドウを開いたときに使う (ここで入力を変えても、設定のデフォルト値は変わらない)
        /// </summary>
        /// <param name="findText">置き換えで検索する文字列の初期値</param>
        /// <param name="prefix">連番と組み合わせる任意の文字列の初期値</param>
        /// <param name="digits">連番の桁数の初期値</param>
        public void ApplyDefaults(string findText, string prefix, int digits)
        {
            FindText = findText;
            Prefix = prefix;
            Digits = digits;
        }


        /// <summary>
        /// 「設定値に戻す」が押されたときのコマンド
        /// フォルダー (設定の JPG・RAW フォルダー) と入力欄 (検索する文字列・任意の文字列・桁数) を、
        /// 現在の設定の値に戻す。設定のフォルダーが無い場合は未選択にする
        /// </summary>
        [RelayCommand]
        private async Task ResetToSettingsAsync()
        {
            ApplyDefaults(
                _settingsService.RenameFindText,
                _settingsService.RenamePrefix,
                _settingsService.RenameDigits
            );

            StorageFolder? jpgFolder = await FolderHelper.GetFolderOrNullAsync(_settingsService.JpgFolder);
            StorageFolder? rawFolder = await FolderHelper.GetFolderOrNullAsync(_settingsService.RawFolder);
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
            await LoadFoldersAsync();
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
            await LoadFoldersAsync();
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
            await LoadFoldersAsync();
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
            await LoadFoldersAsync();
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


        /// <summary>
        /// 選択中のフォルダー直下のファイルを読み込み、プレビューを更新する
        /// </summary>
        private async Task LoadFoldersAsync()
        {
            // 続けてフォルダーを選んだ場合に、読み込みが交錯して一覧が混ざらないよう、読み込んだ結果は最後の読み込みの分だけ使う
            int version = ++_loadVersion;
            StorageFolder? jpgFolder = _jpgFolder;
            StorageFolder? rawFolder = _rawFolder;

            List<StorageFile> jpgFiles = [];
            List<StorageFile> rawFiles = [];
            HashSet<string> existingPaths = new(StringComparer.OrdinalIgnoreCase);
            bool isFailed = false;
            try
            {
                if (jpgFolder is not null)
                {
                    jpgFiles.AddRange(await LoadFolderAsync(jpgFolder, existingPaths, JpgExtension, JpegExtension));
                }

                if (rawFolder is not null)
                {
                    rawFiles.AddRange(await LoadFolderAsync(rawFolder, existingPaths, RawExtensions));
                }
            }
            catch (Exception)
            {
                // フォルダーが移動・削除された、読み込めないなどの場合は、古いプレビューを残さず知らせる
                isFailed = true;
            }

            if (version != _loadVersion)
            {
                return;
            }

            _jpgFiles.Clear();
            _rawFiles.Clear();
            _existingPaths.Clear();
            if (isFailed)
            {
                ResultText = RenameFolderLoadFailedText;
            }
            else
            {
                _jpgFiles.AddRange(jpgFiles);
                _rawFiles.AddRange(rawFiles);
                _existingPaths.UnionWith(existingPaths);
            }

            UpdatePreview();
        }


        /// <summary>
        /// フォルダー直下のファイルのうち、指定した拡張子のものを取得する (大文字小文字は区別しない)
        /// 同名ファイルの上書きを防ぐため、対象外のファイルも含めてパスを控える
        /// フォルダーを読み込めない場合は例外を投げる
        /// </summary>
        /// <param name="folder">対象のフォルダー</param>
        /// <param name="existingPaths">フォルダー内のすべてのファイルのパスを追加する集合</param>
        /// <param name="extensions">対象の拡張子 (例: ".jpg")</param>
        /// <returns>該当するファイルの一覧</returns>
        private static async Task<List<StorageFile>> LoadFolderAsync(
            StorageFolder folder,
            HashSet<string> existingPaths,
            params string[] extensions
        )
        {
            List<StorageFile> result = [];
            IReadOnlyList<StorageFile> files = await folder.GetFilesAsync();
            foreach (StorageFile file in files)
            {
                existingPaths.Add(file.Path);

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
        #endregion フォルダー

        #region 変更方法
        /// <summary>
        /// 変更方法のインデックス (0: 置き換え / 1: 任意の文字列 + 連番)
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsReplaceMode))]
        [NotifyPropertyChangedFor(nameof(IsSequenceMode))]
        public partial int ModeIndex { get; set; } = ReplaceModeIndex;

        /// <summary>
        /// 変更方法が「置き換え」か
        /// </summary>
        public bool IsReplaceMode => ModeIndex == ReplaceModeIndex;

        /// <summary>
        /// 変更方法が「任意の文字列 + 連番」か
        /// </summary>
        public bool IsSequenceMode => ModeIndex == SequenceModeIndex;

        /// <summary>
        /// 置き換え: 検索する文字列
        /// </summary>
        [ObservableProperty]
        public partial string FindText { get; set; } = string.Empty;

        /// <summary>
        /// 置き換え: 置換後の文字列
        /// </summary>
        [ObservableProperty]
        public partial string ReplaceText { get; set; } = string.Empty;

        /// <summary>
        /// 置き換え: 大文字小文字を区別しないか
        /// </summary>
        [ObservableProperty]
        public partial bool IsIgnoreCase { get; set; } = true;

        /// <summary>
        /// 連番: ファイル名の先頭に付ける任意の文字列
        /// </summary>
        [ObservableProperty]
        public partial string Prefix { get; set; } = string.Empty;

        /// <summary>
        /// 連番: 開始番号
        /// </summary>
        [ObservableProperty]
        public partial double StartNumber { get; set; } = DefaultStartNumber;

        /// <summary>
        /// 連番: 桁数 (足りない桁は 0 で埋める)
        /// </summary>
        [ObservableProperty]
        public partial double Digits { get; set; } = DefaultDigits;
        #endregion 変更方法

        #region プレビュー
        /// <summary>
        /// 変更前後のファイル名の一覧 (プレビュー)
        /// </summary>
        public ObservableCollection<RenameItem> PreviewItems { get; } = [];

        /// <summary>
        /// 対象件数・変更件数・エラー件数の表示
        /// </summary>
        [ObservableProperty]
        public partial string SummaryText { get; set; } = string.Empty;

        /// <summary>
        /// リネームを実行できるか (変更があり、エラーが無く、実行中でない)
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ExecuteRenameCommand))]
        public partial bool CanRename { get; set; } = false;


        /// <summary>
        /// プロパティが変更されたときに、入力に関わるものであればプレビューを更新する
        /// </summary>
        /// <param name="e">変更されたプロパティの情報</param>
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            switch (e.PropertyName)
            {
                case nameof(ModeIndex):
                case nameof(FindText):
                case nameof(ReplaceText):
                case nameof(IsIgnoreCase):
                case nameof(Prefix):
                case nameof(StartNumber):
                case nameof(Digits):
                    UpdatePreview();
                    break;
            }
        }


        /// <summary>
        /// 現在の入力から、変更後のファイル名とその状態を計算してプレビューを更新する
        /// </summary>
        private void UpdatePreview()
        {
            PreviewItems.Clear();

            // 両方のフォルダーの対象ファイルを、名前順 (拡張子を除いた名前 → 拡張子) に並べる
            List<StorageFile> sortedFiles = [.. _jpgFiles, .. _rawFiles];
            sortedFiles.Sort(CompareByName);

            // 両方のフォルダーを選択した場合は、名前の対応 (JPG と RAW の組) を確認する
            bool isBothSelected = _jpgFolder is not null && _rawFolder is not null;
            HashSet<string> jpgStems = CreateStemSet(_jpgFiles);
            HashSet<string> rawStems = CreateStemSet(_rawFiles);

            // 連番の場合は、同じ名前 (JPG と RAW の組) に同じ番号を割り当てる
            Dictionary<string, long> numberMap = BuildNumberMap(sortedFiles);

            // 変更後の名前を決める
            List<string> newNames = [];
            foreach (StorageFile file in sortedFiles)
            {
                newNames.Add(CreateNewName(file, numberMap));
            }

            // 重複・既存名の判定に使う情報を、フォルダーごとに区別できるようパスで集める
            HashSet<string> renamedOldPaths = new(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> newPathCounts = new(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < sortedFiles.Count; i++)
            {
                if (!string.Equals(sortedFiles[i].Name, newNames[i], StringComparison.Ordinal))
                {
                    renamedOldPaths.Add(sortedFiles[i].Path);
                }

                string newPath = GetNewPath(sortedFiles[i], newNames[i]);
                newPathCounts[newPath] = newPathCounts.GetValueOrDefault(newPath) + 1;
            }

            // プレビューの各行を作成する
            int changeCount = 0;
            int errorCount = 0;
            for (int i = 0; i < sortedFiles.Count; i++)
            {
                StorageFile file = sortedFiles[i];
                string status = isBothSelected
                    ? GetPairStatus(file, jpgStems, rawStems)
                    : string.Empty;

                // 連番が上限を超える場合は、桁あふれした名前にならないようエラーにする
                if (string.IsNullOrEmpty(status)
                    && numberMap.TryGetValue(Path.GetFileNameWithoutExtension(file.Name), out long number)
                    && number > MaxSequenceNumber)
                {
                    status = StatusNumberTooLarge;
                }

                if (string.IsNullOrEmpty(status))
                {
                    status = GetStatus(file, newNames[i], newPathCounts, renamedOldPaths);
                }

                bool isError = status != StatusRename && status != StatusNoChange;
                RenameItem item = new(file, newNames[i], status, isError);
                PreviewItems.Add(item);

                if (isError)
                {
                    errorCount++;
                }
                else if (item.HasChange)
                {
                    changeCount++;
                }
            }

            SummaryText = string.Format(RenameSummaryFormat, sortedFiles.Count, changeCount, errorCount);
            CanRename = !_isBusy && changeCount > 0 && errorCount == 0;
        }


        /// <summary>
        /// ファイルの、拡張子を除いた名前の集合を作る (大文字小文字を区別しない)
        /// </summary>
        /// <param name="files">対象のファイル</param>
        /// <returns>拡張子を除いた名前の集合</returns>
        private static HashSet<string> CreateStemSet(List<StorageFile> files)
        {
            HashSet<string> stems = new(StringComparer.OrdinalIgnoreCase);
            foreach (StorageFile file in files)
            {
                stems.Add(Path.GetFileNameWithoutExtension(file.Name));
            }

            return stems;
        }


        /// <summary>
        /// 両方のフォルダーを選択した場合に、JPG と RAW の名前が対応しているかを判定する
        /// </summary>
        /// <param name="file">対象のファイル</param>
        /// <param name="jpgStems">JPG の、拡張子を除いた名前の集合</param>
        /// <param name="rawStems">RAW の、拡張子を除いた名前の集合</param>
        /// <returns>対応していない場合はエラーの文言、対応している場合は空文字</returns>
        private static string GetPairStatus(StorageFile file, HashSet<string> jpgStems, HashSet<string> rawStems)
        {
            string stem = Path.GetFileNameWithoutExtension(file.Name);
            bool isRaw = RawExtensions.Contains(Path.GetExtension(file.Name), StringComparer.OrdinalIgnoreCase);

            if (isRaw && !jpgStems.Contains(stem))
            {
                return StatusNoJpg;
            }

            if (!isRaw && !rawStems.Contains(stem))
            {
                return StatusNoRaw;
            }

            return string.Empty;
        }


        /// <summary>
        /// ファイルを「拡張子を除いた名前 → 拡張子」の順で比較する (大文字小文字は区別しない)
        /// </summary>
        /// <param name="x">比較するファイル</param>
        /// <param name="y">比較するファイル</param>
        /// <returns>比較結果</returns>
        private static int CompareByName(StorageFile x, StorageFile y)
        {
            int result = string.Compare(
                Path.GetFileNameWithoutExtension(x.Name),
                Path.GetFileNameWithoutExtension(y.Name),
                StringComparison.OrdinalIgnoreCase
            );
            if (result != 0)
            {
                return result;
            }

            return string.Compare(
                Path.GetExtension(x.Name),
                Path.GetExtension(y.Name),
                StringComparison.OrdinalIgnoreCase
            );
        }


        /// <summary>
        /// 連番モードで、拡張子を除いた名前ごとに番号を割り当てる
        /// 同じ名前のファイル (JPG と RAW の組) には同じ番号を割り当てる
        /// </summary>
        /// <param name="sortedFiles">名前順に並べた対象ファイル</param>
        /// <returns>拡張子を除いた名前と番号の対応 (連番モード以外は空)</returns>
        private Dictionary<string, long> BuildNumberMap(List<StorageFile> sortedFiles)
        {
            Dictionary<string, long> numberMap = new(StringComparer.OrdinalIgnoreCase);
            if (!IsSequenceMode)
            {
                return numberMap;
            }

            // 開始番号が上限付近でも足し算で桁あふれしない (負の数にならない) よう、long で数える
            // (上限を超えた番号は、プレビューでエラーにしてリネームさせない)
            long startNumber = ToInt(StartNumber, DefaultStartNumber, MinStartNumber, int.MaxValue);
            foreach (StorageFile file in sortedFiles)
            {
                string stem = Path.GetFileNameWithoutExtension(file.Name);
                if (!numberMap.ContainsKey(stem))
                {
                    numberMap[stem] = startNumber + numberMap.Count;
                }
            }

            return numberMap;
        }


        /// <summary>
        /// 現在の変更方法に従って、ファイルの変更後の名前を作成する (拡張子は変更しない)
        /// </summary>
        /// <param name="file">対象のファイル</param>
        /// <param name="numberMap">連番モードの番号の対応</param>
        /// <returns>変更後のファイル名</returns>
        private string CreateNewName(StorageFile file, Dictionary<string, long> numberMap)
        {
            string stem = Path.GetFileNameWithoutExtension(file.Name);
            string extension = Path.GetExtension(file.Name);

            if (IsSequenceMode)
            {
                int digits = ToInt(Digits, DefaultDigits, MinDigits, MaxDigits);
                string number = numberMap[stem].ToString().PadLeft(digits, PadChar);
                return Prefix + number + extension;
            }

            // 検索する文字列が空の場合は何も置き換えない
            if (string.IsNullOrEmpty(FindText))
            {
                return file.Name;
            }

            StringComparison comparison = IsIgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return stem.Replace(FindText, ReplaceText, comparison) + extension;
        }


        /// <summary>
        /// 変更後のファイルのパス (同じフォルダー内で名前だけを変えたパス) を返す
        /// </summary>
        /// <param name="file">対象のファイル</param>
        /// <param name="newName">変更後のファイル名</param>
        /// <returns>変更後のファイルのパス</returns>
        private static string GetNewPath(StorageFile file, string newName)
        {
            return Path.Combine(Path.GetDirectoryName(file.Path) ?? string.Empty, newName);
        }


        /// <summary>
        /// 変更後の名前の状態 (変更・変更なし・エラー) を判定する
        /// </summary>
        /// <param name="file">対象のファイル</param>
        /// <param name="newName">変更後のファイル名</param>
        /// <param name="newPathCounts">変更後のパスごとの件数</param>
        /// <param name="renamedOldPaths">名前が変わるファイルの、変更前のパス</param>
        /// <returns>状態の表示文言</returns>
        private string GetStatus(
            StorageFile file,
            string newName,
            Dictionary<string, int> newPathCounts,
            HashSet<string> renamedOldPaths
        )
        {
            if (string.Equals(file.Name, newName, StringComparison.Ordinal))
            {
                return StatusNoChange;
            }

            if (string.IsNullOrEmpty(Path.GetFileNameWithoutExtension(newName)))
            {
                return StatusEmpty;
            }

            if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return StatusInvalid;
            }

            string newPath = GetNewPath(file, newName);
            if (newPathCounts[newPath] > 1)
            {
                return StatusDuplicate;
            }

            // 既存のファイルと同名になる場合はエラー (そのファイル自身も名前が変わる場合は問題ない)
            if (_existingPaths.Contains(newPath) && !renamedOldPaths.Contains(newPath))
            {
                return StatusExists;
            }

            return StatusRename;
        }


        /// <summary>
        /// 数値を整数に変換し、範囲内に収める (数値でない場合は既定値を返す)
        /// </summary>
        /// <param name="value">変換する数値</param>
        /// <param name="fallback">数値でない場合の既定値</param>
        /// <param name="min">下限</param>
        /// <param name="max">上限</param>
        /// <returns>範囲内に収めた整数</returns>
        private static int ToInt(double value, int fallback, int min, int max)
        {
            if (double.IsNaN(value))
            {
                return fallback;
            }

            return (int)Math.Clamp(Math.Round(value), min, max);
        }
        #endregion プレビュー

        #region 実行
        /// <summary>
        /// 実行結果のメッセージ
        /// </summary>
        [ObservableProperty]
        public partial string ResultText { get; set; } = string.Empty;

        /// <summary>
        /// リネームが成功したときに、変更したフォルダーのパスを通知するイベント (フォルダーごとに1回)
        /// </summary>
        public event Action<string>? Renamed;


        /// <summary>
        /// 「リネーム実行」が押されたときのコマンド
        /// すべて成功するか、失敗した場合は元の名前に戻す (一部だけが変更された状態を残さない)
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanRename))]
        private async Task ExecuteRenameAsync()
        {
            // 変更対象 (エラーが無く、名前が変わるもの) を、失敗時に戻す名前と一緒に集める
            List<(StorageFile File, string NewName, string OldName)> renamePairs = [];
            HashSet<string> folderPaths = new(StringComparer.OrdinalIgnoreCase);
            foreach (RenameItem item in PreviewItems)
            {
                if (item.HasChange && !item.IsError)
                {
                    renamePairs.Add((item.File, item.NewName, item.OldName));
                    folderPaths.Add(Path.GetDirectoryName(item.File.Path) ?? string.Empty);
                }
            }

            if (renamePairs.Count == 0)
            {
                return;
            }

            _isBusy = true;
            CanRename = false;
            ResultText = string.Empty;

            // 失敗した場合は、変更済みのファイルを含めて元の名前に戻す (戻すときは1件失敗しても残りを続ける)
            string? failedName = await RenameAllAsync(renamePairs);
            bool isSuccess = failedName is null;
            List<string> restoreFailures = isSuccess ? [] : await RestoreAllAsync(renamePairs);

            _isBusy = false;
            if (isSuccess)
            {
                ResultText = string.Format(RenameResultFormat, renamePairs.Count);
            }
            else if (restoreFailures.Count > 0)
            {
                ResultText = string.Format(
                    RestoreFailedFormat,
                    failedName,
                    restoreFailures.Count,
                    FormatRestoreFailures(restoreFailures)
                );
            }
            else
            {
                ResultText = string.Format(RenameFailedFormat, failedName);
            }

            // ディスクの状態を読み直して、プレビューを更新する
            await LoadFoldersAsync();

            if (isSuccess)
            {
                foreach (string folderPath in folderPaths)
                {
                    Renamed?.Invoke(folderPath);
                }
            }
        }


        /// <summary>
        /// 複数のファイルの名前を、衝突しないように2段階で変更する
        /// 同名のファイルがある・使用中などで変更できないファイルがあった場合は、そこで止める (上書きはしない)
        /// </summary>
        /// <param name="pairs">ファイルと変更後の名前・元の名前の組</param>
        /// <returns>変更できなかったファイルの元の名前 (すべて変更できた場合は null)</returns>
        private static async Task<string?> RenameAllAsync(
            List<(StorageFile File, string NewName, string OldName)> pairs
        )
        {
            // 1段階目: 名前の入れ替わりなどによる衝突を避けるため、いったん一時的な名前にする
            foreach ((StorageFile File, string NewName, string OldName) pair in pairs)
            {
                try
                {
                    await pair.File.RenameAsync(CreateTempName(), NameCollisionOption.FailIfExists);
                }
                catch (Exception)
                {
                    return pair.OldName;
                }
            }

            // 2段階目: 変更後の名前にする
            foreach ((StorageFile File, string NewName, string OldName) pair in pairs)
            {
                try
                {
                    await pair.File.RenameAsync(pair.NewName, NameCollisionOption.FailIfExists);
                }
                catch (Exception)
                {
                    return pair.OldName;
                }
            }

            return null;
        }


        /// <summary>
        /// 名前を変更したファイルを、元の名前に戻す (1件失敗しても、残りのファイルは戻し続ける)
        /// 名前の入れ替わりにも対応できるよう、変更したファイルをいったん一時的な名前にしてから元の名前にする
        /// </summary>
        /// <param name="pairs">ファイルと変更後の名前・元の名前の組</param>
        /// <returns>元の名前に戻せなかったファイルの表示 (元の名前と今の名前。すべて戻せた場合は空)</returns>
        private static async Task<List<string>> RestoreAllAsync(
            List<(StorageFile File, string NewName, string OldName)> pairs
        )
        {
            // 名前が変わったファイル (一時的な名前のままのファイルを含む) だけを戻す
            List<(StorageFile File, string NewName, string OldName)> targets = [];
            foreach ((StorageFile File, string NewName, string OldName) pair in pairs)
            {
                if (!string.Equals(pair.File.Name, pair.OldName, StringComparison.Ordinal))
                {
                    targets.Add(pair);
                }
            }

            // 1段階目: 元の名前を別のファイルが使っていても衝突しないよう、一時的な名前にする (失敗しても続ける)
            foreach ((StorageFile File, string NewName, string OldName) pair in targets)
            {
                try
                {
                    await pair.File.RenameAsync(CreateTempName(), NameCollisionOption.FailIfExists);
                }
                catch (Exception)
                {
                    // 2段階目で、そのままの名前から元の名前に戻してみる
                }
            }

            // 2段階目: 元の名前に戻す (戻せなかったファイルは、元の名前と今の名前を控えて続ける)
            List<string> failures = [];
            foreach ((StorageFile File, string NewName, string OldName) pair in targets)
            {
                try
                {
                    await pair.File.RenameAsync(pair.OldName, NameCollisionOption.FailIfExists);
                }
                catch (Exception)
                {
                    failures.Add(string.Format(RestoreFailedItemFormat, pair.OldName, pair.File.Name));
                }
            }

            return failures;
        }


        /// <summary>
        /// 名前の入れ替わりによる衝突を避けるための、一時的なファイル名を作る (GUID + .renametmp)
        /// </summary>
        /// <returns>一時的なファイル名</returns>
        private static string CreateTempName()
        {
            return Guid.NewGuid().ToString(GuidFormat) + TempFileSuffix;
        }


        /// <summary>
        /// 元の名前に戻せなかったファイルの一覧を、表示用に1行ずつ並べる (多い場合は先頭の分だけと件数を表示する)
        /// </summary>
        /// <param name="failures">元の名前に戻せなかったファイルの表示</param>
        /// <returns>表示用の文字列</returns>
        private static string FormatRestoreFailures(List<string> failures)
        {
            List<string> lines = [.. failures.Take(MaxRestoreFailedItems)];
            if (failures.Count > MaxRestoreFailedItems)
            {
                lines.Add(string.Format(RestoreFailedMoreFormat, failures.Count - MaxRestoreFailedItems));
            }

            return string.Join("\n", lines);
        }
        #endregion 実行
    }
}
