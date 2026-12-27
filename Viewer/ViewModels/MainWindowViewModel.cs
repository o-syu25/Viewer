/// <summary>
/// - MainWindowViewModel.cs
/// - MainWindowのViewModel
/// </summary>

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Text;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.System;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Enums;

using Viewer.Helpers;

using Viewer.Models;

using Viewer.Services;

using static Viewer.Constants.ExportConstants;
using static Viewer.Constants.FileConstants;
using static Viewer.Constants.ImageCompareConstants;
using static Viewer.Constants.MetadataConstants;
using static Viewer.Constants.SettingsConstants;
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
        /// テーマの切り替えを行うサービス
        /// </summary>
        private readonly IThemeService _themeService;

        /// <summary>
        /// 設定の保存・読み込みを行うサービス
        /// </summary>
        private readonly ISettingsService _settingsService;


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="windowService">ウィンドウの表示・管理を行うサービス</param>
        /// <param name="themeService">テーマの切り替えを行うサービス</param>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス</param>
        public MainWindowViewModel(
            IWindowService windowService,
            IThemeService themeService,
            ISettingsService settingsService
        )
        {
            _windowService = windowService;
            _themeService = themeService;
            _settingsService = settingsService;

            // 前回の表示状態 (ファイル名一覧・メタデータの表示/非表示、並び順) に戻す
            IsFileListVisible = _settingsService.IsFileListVisible;
            MetaDataProperties.IsMetadataVisible = _settingsService.IsMetadataVisible;
            _sortMode = _settingsService.SortMode;
            UpdateSortState();

            // 前回までに開いたフォルダーを、ファイルメニューの「最近開いたフォルダー」に出す
            foreach (string path in _settingsService.RecentFolders)
            {
                RecentFolders.Add(path);
            }

            // 前回選んだテーマに、表示メニューのチェックを合わせる
            UpdateThemeChecks();

            // 設定画面でテーマが変わったときも、表示メニューのチェックを合わせる
            _themeService.ThemeChanged += OnThemeChanged;

            // リネームウィンドウでファイル名が変わったら、必要に応じて画像の一覧を読み直す
            _windowService.FolderRenamed += OnFolderRenamed;

            // 2枚並べて比較で「左を残す」「右を残す」が押されたら、残さない方の画像を delete フォルダーへ移動する
            _windowService.ImageDeleteRequested += OnImageDeleteRequested;

            // 2枚並べて比較のウィンドウを閉じたら、比較し終えたチェックを外す (続けて別の2枚をチェックしやすくする)
            _windowService.ImageCompareWindowClosed += OnImageCompareWindowClosed;
        }
        #endregion 初期化

        #region ヘッダー
        #region ファイル
        /// <summary>
        /// 画像ファイルの一覧を取得するごとに増やす番号 (古い取得の結果で、新しい一覧を上書きしないために使う)
        /// </summary>
        private int _loadVersion = 0;

        /// <summary>
        /// フォルダーの読み込みを取り消すためのトークン元 (読み込み中でなければ null)
        /// </summary>
        private CancellationTokenSource? _loadCts;

        /// <summary>
        /// フォルダーを読み込み中か (読み込み中はフッターに進み具合と「キャンセル」を表示する)
        /// </summary>
        [ObservableProperty]
        public partial bool IsLoadingFolder { get; set; } = false;

        /// <summary>
        /// フォルダーの読み込み中にフッターに表示する進み具合
        /// </summary>
        [ObservableProperty]
        public partial string LoadProgressText { get; set; } = string.Empty;


        /// <summary>
        /// フッターの「キャンセル」(フォルダーの読み込み中) が押されたときのコマンド
        /// 読み込みをやめて、開いていたフォルダーの表示をそのまま残す
        /// </summary>
        [RelayCommand]
        private void CancelLoad() => _loadCts?.Cancel();


        /// <summary>
        /// フォルダーの読み込みの進み具合を、フッターに表示する (古い読み込み・取り消した読み込みの分は表示しない)
        /// </summary>
        /// <param name="cts">進み具合を知らせた読み込みのトークン元</param>
        /// <param name="text">表示する進み具合</param>
        private void ReportLoadProgress(CancellationTokenSource cts, string text)
        {
            if (_loadCts == cts && !cts.IsCancellationRequested)
            {
                LoadProgressText = text;
            }
        }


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

            await OpenFolderAsync(folder, false);
        }


        /// <summary>
        /// 起動時に、設定の JPG フォルダーを開く
        /// フォルダーが無い・開けない場合は、エラーを表示せずに、何も開かずに起動する
        /// </summary>
        public async Task OpenStartupFolderAsync()
        {
            try
            {
                string path = _settingsService.JpgFolder;
                if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                {
                    return;
                }

                StorageFolder folder = await StorageFolder.GetFolderFromPathAsync(path);
                await OpenFolderAsync(folder, true);
            }
            catch (Exception)
            {
                // アクセスできないなどで開けなかった場合は、何も開かずに起動する
            }
        }


        /// <summary>
        /// フォルダーを開いて、画像ファイルの一覧を表示する
        /// </summary>
        /// <param name="folder">開くフォルダー</param>
        /// <param name="isStartup">起動時に自動で開く場合は true (エラーを表示せず、画像が無いフォルダーも開く)</param>
        private async Task OpenFolderAsync(StorageFolder folder, bool isStartup)
        {
            // 画像ファイルの一覧を取得する (取得中はフッターのフォルダーアイコンをグレーにする)
            int version = ++_loadVersion;
            bool wasLoaded = IsFolderLoaded;
            IsFolderLoaded = false;

            // 一覧の取得中に起きた変更も取りこぼさないよう、一覧を取得する前に監視を始めておく
            // (変更の反映は、このフォルダーに切り替えてから行う)
            FolderWatcher? watcher = CreateFolderWatcher(folder.Path);

            // 画像が多いと時間がかかるため、読み込み中はフッターに進み具合と「キャンセル」を表示する
            // (前の読み込みが続いていれば取り消す。新しい方の結果だけを使う)
            _loadCts?.Cancel();
            using CancellationTokenSource cts = new();
            _loadCts = cts;
            LoadProgressText = FolderLoadingText;
            IsLoadingFolder = true;

            List<ImageFileEntry>? entries;
            try
            {
                Progress<int> found = new(count =>
                    ReportLoadProgress(cts, string.Format(FolderLoadProgressFormat, count)));
                entries = await GetImageEntriesAsync(folder, found, cts.Token);

                // 撮影日時順の場合は、表示する前に撮影日時を読み込む (取得中・読み込み中に別のフォルダーを開いた場合は、
                // 新しい方の結果を残す)
                if (entries is not null && version == _loadVersion && !cts.IsCancellationRequested)
                {
                    int total = entries.Count;
                    Progress<int> loaded = new(count =>
                        ReportLoadProgress(cts, string.Format(DateTakenLoadProgressFormat, count, total)));
                    await LoadDatesBeforeShowAsync(entries, loaded, cts.Token);
                }
            }
            finally
            {
                if (_loadCts == cts)
                {
                    _loadCts = null;
                    IsLoadingFolder = false;
                    LoadProgressText = string.Empty;
                }
            }

            if (version != _loadVersion)
            {
                watcher?.Dispose();
                return;
            }

            // 「キャンセル」が押された場合は、読み込みをやめて、開いていたフォルダーの表示をそのまま残す
            if (cts.IsCancellationRequested)
            {
                watcher?.Dispose();
                IsFolderLoaded = wasLoaded;
                return;
            }

            // 一覧を取得できない場合は、現在開いているフォルダーのままにする (起動時は、エラーを表示しない)
            // 画像が1件もない場合も同じ。ただし起動時は、作ったばかりの空のフォルダーを開いて、
            // 画像が追加されるのを待つ (起動のたびにエラーを表示しないため)
            bool isEmpty = entries is not null && entries.Count == 0;
            if (entries is null || (isEmpty && !isStartup))
            {
                watcher?.Dispose();
                IsFolderLoaded = wasLoaded;
                if (!isStartup)
                {
                    string message = entries is null ? OpenFolderFailedText : $"{NoImageFilesText}\n{folder.Path}";
                    await ShowDialogAsync(OpenFolderTitle, message, null);
                }

                return;
            }

            // 比較ウィンドウ・Delete・エクスプローラーで開く機能で参照できるよう、開いたフォルダーを保持する
            _currentFolder = folder;
            OpenFolderInExplorerCommand.NotifyCanExecuteChanged();
            RefreshFolderCommand.NotifyCanExecuteChanged();
            FolderPath = folder.Path;
            AddRecentFolder(folder.Path);

            // 前のフォルダーの監視を終了し、このフォルダーの変更を一覧へ反映し始める
            StartWatching(watcher);

            // 違うフォルダーのファイルが戻ってこないよう、前のフォルダーで削除した記録は消す
            ClearUndo();
            await ShowEntriesAsync(entries);
        }


        /// <summary>
        /// フォルダー直下の画像ファイルの一覧を、ファイル名順 (大文字小文字は区別しない) で取得する
        /// 画像そのものは読み込まず、パスだけを集めるため、ファイル数が多くてもすぐに一覧がそろう
        /// </summary>
        /// <param name="folder">対象のフォルダー</param>
        /// <param name="progress">見つけた画像の件数を知らせる先 (知らせない場合は null)</param>
        /// <param name="token">取り消しのトークン</param>
        /// <returns>画像ファイルの一覧 (フォルダーを読み込めない場合・取り消された場合は null)</returns>
        private static async Task<List<ImageFileEntry>?> GetImageEntriesAsync(
            StorageFolder folder,
            IProgress<int>? progress = null,
            CancellationToken token = default
        )
        {
            string folderPath = folder.Path;
            try
            {
                // ファイル数が多い場合に画面が止まらないよう、別スレッドで列挙する
                return await Task.Run(() => EnumerateImageEntries(folderPath, progress, token), token);
            }
            catch (Exception)
            {
                return null;
            }
        }


        /// <summary>
        /// フォルダー直下の画像ファイルを列挙して、ファイル名順に並べる
        /// 隠しファイル・システムファイルと、アクセスできないファイルは対象にしない
        /// </summary>
        /// <param name="folderPath">対象のフォルダーのパス</param>
        /// <param name="progress">見つけた画像の件数を知らせる先 (FolderLoadProgressInterval 件ごと。知らせない場合は null)</param>
        /// <param name="token">取り消しのトークン (取り消されたら OperationCanceledException を投げる)</param>
        /// <returns>画像ファイルの一覧</returns>
        private static List<ImageFileEntry> EnumerateImageEntries(
            string folderPath,
            IProgress<int>? progress,
            CancellationToken token
        )
        {
            HashSet<string> extensions = new(ImageExtensions, StringComparer.OrdinalIgnoreCase);
            EnumerationOptions options = new() { AttributesToSkip = SkippedFileAttributes };
            List<ImageFileEntry> entries = [];
            foreach (string path in Directory.EnumerateFiles(folderPath, AllFilesPattern, options))
            {
                token.ThrowIfCancellationRequested();
                if (extensions.Contains(Path.GetExtension(path)))
                {
                    entries.Add(new ImageFileEntry(path));
                    if (entries.Count % FolderLoadProgressInterval == 0)
                    {
                        progress?.Report(entries.Count);
                    }
                }
            }

            entries.Sort(CompareByName);
            return entries;
        }


        /// <summary>
        /// 画像の一覧の並び順 (ファイル名の自然順。エクスプローラーと同じく IMG2 は IMG10 より前。
        /// 大文字小文字は区別しない) で比較する
        /// </summary>
        /// <param name="x">比較する項目</param>
        /// <param name="y">比較する項目</param>
        /// <returns>比較結果</returns>
        private static int CompareByName(ImageFileEntry x, ImageFileEntry y)
        {
            return NaturalStringComparer.Compare(x.Name, y.Name);
        }


        /// <summary>
        /// 取得した画像ファイルの一覧に入れ替えて、先頭の画像を表示する
        /// </summary>
        /// <param name="entries">画像ファイルの一覧</param>
        private async Task ShowEntriesAsync(List<ImageFileEntry> entries)
        {
            // 一覧を入れ替える前に未選択にして、ファイル名一覧の選択の変化で画像を切り替えないようにする
            // (選択も未選択に戻しておき、入れ替え後に先頭を選んだときに必ず選択が反映されるようにする)
            _currentIndex = NoSelectionIndex;
            UpdatePosition();

            // 選んでいる並び順で並べる (アプリを起動している間は、別のフォルダーを開いても並び順を引き継ぐ)
            entries.Sort(CompareEntries);
            FileEntries = new(entries);
            TotalCount = entries.Count;
            IsFolderLoaded = true;

            if (entries.Count == 0)
            {
                ClearSelection();
                return;
            }

            await SelectFileAtAsync(0);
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

            int version = ++_loadVersion;
            IsFolderLoaded = false;
            List<ImageFileEntry> entries = await GetImageEntriesAsync(_currentFolder) ?? [];
            if (version == _loadVersion)
            {
                await LoadDatesBeforeShowAsync(entries);
            }

            if (version != _loadVersion)
            {
                return;
            }

            await ShowEntriesAsync(entries);
        }


        /// <summary>
        /// ファイルメニューの「最新の状態に更新」、F5 のコマンド (フォルダーを開いている場合だけ実行できる)
        /// フォルダーを読み直して追加・削除・リネームを一覧へ反映し、表示中の画像とメタデータも読み直す
        /// 表示中の画像・チェック・元に戻す記録はそのまま残す。撮影日時順の場合は、撮影日時も読み直す
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenFolderInExplorer))]
        private async Task RefreshFolderAsync()
        {
            StorageFolder? folder = _currentFolder;
            if (folder is null)
            {
                return;
            }

            if (!await SyncWithFolderAsync(folder, () => folder == _currentFolder))
            {
                await ShowDialogAsync(RefreshFolderTitle, OpenFolderFailedText, null);
                return;
            }

            // 読み直している間に別のフォルダーを開いた場合は、新しいフォルダーをそのまま表示する
            if (folder != _currentFolder)
            {
                return;
            }

            // 外部で画像を書き換えた場合に備えて、表示中の画像とメタデータを読み直す
            if (_currentIndex >= 0 && _currentIndex < FileEntries.Count)
            {
                await SelectFileAtAsync(_currentIndex);
            }

            // 外部で撮影日時を書き換えた場合に備えて、撮影日時順の場合は撮影日時を読み直して並べ替える
            if (IsDateSortMode)
            {
                foreach (ImageFileEntry entry in FileEntries)
                {
                    entry.ResetDateTaken();
                }

                await RefreshDateSortAsync(true);
            }
        }


        /// <summary>
        /// フォルダーの実際のファイルの一覧を取得し直して、一覧との差分 (追加・削除) を反映する
        /// 表示中の画像が残っていれば、その画像の表示を続ける
        /// (最新の状態に更新したとき・フォルダーの監視で通知を取りこぼした可能性があるときに使う)
        /// </summary>
        /// <param name="folder">開いているフォルダー</param>
        /// <param name="isStillCurrent">取得し終えたときに、まだ反映してよいか (別のフォルダーを開いていないか)</param>
        /// <returns>フォルダーを読み込めた場合は true (反映しなかった場合も含む)</returns>
        private async Task<bool> SyncWithFolderAsync(StorageFolder folder, Func<bool> isStillCurrent)
        {
            List<ImageFileEntry>? latest = await GetImageEntriesAsync(folder);
            if (latest is null)
            {
                return false;
            }

            if (!isStillCurrent())
            {
                return true;
            }

            HashSet<string> latestPaths = new(StringComparer.OrdinalIgnoreCase);
            foreach (ImageFileEntry entry in latest)
            {
                latestPaths.Add(entry.Path);
            }

            HashSet<string> listedPaths = new(StringComparer.OrdinalIgnoreCase);
            foreach (ImageFileEntry entry in FileEntries)
            {
                listedPaths.Add(entry.Path);
            }

            HashSet<string> touchedPaths = new(latestPaths, StringComparer.OrdinalIgnoreCase);
            touchedPaths.UnionWith(listedPaths);

            // 取得している間に起きた変更 (Delete・外部での追加や削除) で、取得結果が古くなっている場合がある
            // 取得結果と一覧が食い違うファイルは、反映する直前に実際にあるかを確かめる
            // (取得後に削除された画像を一覧に戻したり、取得後に追加された画像を一覧から消したりしないため)
            ApplyFolderChanges(
                touchedPaths,
                [],
                path => (latestPaths.Contains(path) && listedPaths.Contains(path)) || IsTargetFile(path)
            );
            return true;
        }
        #endregion ファイル

        #region 最近開いたフォルダー
        /// <summary>
        /// 最近開いたフォルダー (新しい順。最大 MaxRecentFolders 件。ファイルメニューに表示する)
        /// </summary>
        public ObservableCollection<string> RecentFolders { get; } = [];

        /// <summary>
        /// 最近開いたフォルダーが1件以上あるか
        /// </summary>
        public bool HasRecentFolders => RecentFolders.Count > 0;


        /// <summary>
        /// ファイルメニューの「最近開いたフォルダー」の各項目が押されたときのコマンド
        /// フォルダーが移動・削除されて開けない場合は知らせて、履歴から外す
        /// </summary>
        /// <param name="path">開くフォルダーのパス</param>
        [RelayCommand]
        private async Task OpenRecentFolderAsync(string path)
        {
            StorageFolder? folder = await FolderHelper.GetFolderOrNullAsync(path);
            if (folder is null)
            {
                RemoveRecentFolder(path);
                await ShowDialogAsync(OpenFolderTitle, string.Format(RecentFolderMissingFormat, path), null);
                return;
            }

            await OpenFolderAsync(folder, false);
        }


        /// <summary>
        /// ファイルメニューの「最近開いたフォルダー」の「履歴を消去」が押されたときのコマンド (履歴がある場合だけ実行できる)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasRecentFolders))]
        private void ClearRecentFolders()
        {
            RecentFolders.Clear();
            SaveRecentFolders();
        }


        /// <summary>
        /// 開いたフォルダーを、最近開いたフォルダーの先頭に入れる (既にある場合は先頭へ移し、古いものから消す)
        /// </summary>
        /// <param name="path">開いたフォルダーのパス</param>
        private void AddRecentFolder(string path)
        {
            RemoveMatchingRecentFolders(path);
            RecentFolders.Insert(0, path);
            while (RecentFolders.Count > MaxRecentFolders)
            {
                RecentFolders.RemoveAt(RecentFolders.Count - 1);
            }

            SaveRecentFolders();
        }


        /// <summary>
        /// 最近開いたフォルダーから外す (開けなかったとき)
        /// </summary>
        /// <param name="path">外すフォルダーのパス</param>
        private void RemoveRecentFolder(string path)
        {
            RemoveMatchingRecentFolders(path);
            SaveRecentFolders();
        }


        /// <summary>
        /// 最近開いたフォルダーから、同じパスのものを外す (大文字小文字は区別しない。保存はしない)
        /// </summary>
        /// <param name="path">外すフォルダーのパス</param>
        private void RemoveMatchingRecentFolders(string path)
        {
            for (int i = RecentFolders.Count - 1; i >= 0; i--)
            {
                if (string.Equals(RecentFolders[i], path, StringComparison.OrdinalIgnoreCase))
                {
                    RecentFolders.RemoveAt(i);
                }
            }
        }


        /// <summary>
        /// 最近開いたフォルダーを保存し、「履歴を消去」を押せるかを更新する
        /// </summary>
        private void SaveRecentFolders()
        {
            _settingsService.RecentFolders = [.. RecentFolders];
            ClearRecentFoldersCommand.NotifyCanExecuteChanged();
        }
        #endregion 最近開いたフォルダー

        #region 終了
        /// <summary>
        /// ヘッダーメニューの「終了」が押されたとき (Ctrl+W) のコマンド
        /// </summary>
        [RelayCommand]
        private void Exit() => _windowService.Exit();
        #endregion 終了

        #region リネーム
        /// <summary>
        /// ヘッダーメニュー・ファイル名一覧の右クリックの「ファイル名の一括変更」が押されたとき (Ctrl+R) のコマンド
        /// リネームウィンドウを開く (開いているフォルダーがあれば、JPG フォルダーの初期値にする。既に開いている場合は前面に出す)
        /// </summary>
        [RelayCommand]
        private void OpenRenameWindow() => _windowService.ShowRenameWindow(_currentFolder);


        /// <summary>
        /// リネームウィンドウでファイル名が変わったときに、開いているフォルダーであれば画像の一覧を読み直す
        /// </summary>
        /// <param name="folderPath">リネームしたフォルダーのパス</param>
        private void OnFolderRenamed(string folderPath)
        {
            _ = ReloadIfCurrentFolderAsync(folderPath);
        }
        #endregion リネーム

        #region 振り分け
        /// <summary>
        /// ヘッダーメニューの「RAW と JPG の振り分け」が押されたとき (Ctrl+Shift+S) のコマンド
        /// 振り分けウィンドウを開く (既に開いている場合は前面に出す。フォルダーは開くたびに選び直す)
        /// </summary>
        [RelayCommand]
        private void OpenDistributeWindow() => _windowService.ShowDistributeWindow();
        #endregion 振り分け

        #region 設定
        /// <summary>
        /// ヘッダーメニューの「設定を開く」が押されたとき (Ctrl+,) のコマンド
        /// 設定ウィンドウを開く (既に開いている場合は前面に出す)
        /// </summary>
        [RelayCommand]
        private void OpenSettings() => _windowService.ShowSettingsWindow();


        /// <summary>
        /// テーマが変更されたときに、表示メニューのチェックを合わせる
        /// </summary>
        /// <param name="theme">変更後のテーマ</param>
        private void OnThemeChanged(AppTheme theme) => UpdateThemeChecks();
        #endregion 設定

        #region 表示
        #region メタデータ
        public partial class MetaDataProperty : ObservableObject
        {
            /// <summary>
            /// メタデータ表示部の表示/非表示 (既定は表示。Ctrl+I・表示メニューで切り替える)
            /// </summary>
            [ObservableProperty]
            public partial bool IsMetadataVisible { get; set; } = true;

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
        /// <param name="entry">メタデータを取得する画像の一覧の項目 (表示中の画像か確かめるために使う)</param>
        /// <param name="file">メタデータを取得する画像ファイル</param>
        private async Task LoadMetadataAsync(ImageFileEntry entry, StorageFile file)
        {
            // CSV 出力と同じ値を表示するよう、読み込みは ImageMetadataReader にまとめている
            ImageMetadata metadata = await ImageMetadataReader.ReadAsync(file);

            // 読み込み中に別の画像へ切り替わっていた場合は、新しい画像の表示に古い値が混ざらないよう書き込まない
            if (!IsCurrentEntry(entry))
            {
                return;
            }

            // 取得できなかった項目は "-" を表示する
            MetaDataProperties.MetaFileName = file.Name;
            MetaDataProperties.MetaFileSize = metadata.FileSize is ulong size
                ? FileSizeFormatter.Format(size)
                : Placeholder;
            MetaDataProperties.MetaDateTaken = metadata.DateTaken?.ToString(DateTakenFormat) ?? Placeholder;
            MetaDataProperties.MetaCamera = metadata.Camera ?? Placeholder;
            MetaDataProperties.MetaWidth = metadata.Width?.ToString() ?? Placeholder;
            MetaDataProperties.MetaHeight = metadata.Height?.ToString() ?? Placeholder;
            MetaDataProperties.MetaLensModel = metadata.LensModel ?? Placeholder;
            MetaDataProperties.MetaIso = metadata.Iso?.ToString() ?? Placeholder;

            // シャッタースピード (1秒未満は 1/N 秒の形式で表示する。CSV 出力と同じ形にする)
            MetaDataProperties.MetaExposure = metadata.ExposureTime is double exp
                ? ExposureFormatter.Format(exp)
                : Placeholder;

            // F値
            MetaDataProperties.MetaFNumber = metadata.FNumber is double fn
                ? $"F{fn.ToString(DecimalFormat)}"
                : Placeholder;

            // 焦点距離 (mm単位で表示する)
            MetaDataProperties.MetaFocalLength = metadata.FocalLength is double fl
                ? $"{fl.ToString(DecimalFormat)} mm"
                : Placeholder;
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
        /// 「表示」メニューの「メタデータの表示/非表示」、Ctrl+I のコマンド
        /// </summary>
        [RelayCommand]
        private void ToggleMetadata()
        {
            MetaDataProperties.IsMetadataVisible = !MetaDataProperties.IsMetadataVisible;

            // 次回の起動時も同じ表示状態にする
            _settingsService.IsMetadataVisible = MetaDataProperties.IsMetadataVisible;
        }
        #endregion メタデータ

        #region ファイル名一覧
        /// <summary>
        /// ファイル名一覧 (サイドパネル) の表示/非表示
        /// </summary>
        [ObservableProperty]
        public partial bool IsFileListVisible { get; set; } = true;

        /// <summary>
        /// ファイル名一覧で選択している行 (表示中の画像の番号と連動する。未選択時は -1)
        /// </summary>
        [ObservableProperty]
        public partial int SelectedFileIndex { get; set; } = NoSelectionIndex;


        /// <summary>
        /// ファイル名一覧で行が選ばれたときに、その画像に移動する
        /// 画像の切り替えで選択を合わせた場合 (表示中の画像と同じ行) は何もしない
        /// </summary>
        /// <param name="value">選ばれた行の番号</param>
        partial void OnSelectedFileIndexChanged(int value)
        {
            // フォルダーの監視で一覧を更新している間は、一覧の選択が一時的に動くため画像を切り替えない
            if (_isSyncingList)
            {
                return;
            }

            if (value >= 0 && value != _currentIndex)
            {
                _ = SelectFileAtAsync(value);
            }
        }


        /// <summary>
        /// 「表示」メニューの「ファイル名一覧の表示/非表示」、Ctrl+L のコマンド
        /// </summary>
        [RelayCommand]
        private void ToggleFileList() => IsFileListVisible = !IsFileListVisible;


        /// <summary>
        /// ファイル名一覧の表示/非表示が変わったときに、次回の起動時も同じ表示状態にするため保存する
        /// </summary>
        /// <param name="value">表示するか</param>
        partial void OnIsFileListVisibleChanged(bool value)
        {
            _settingsService.IsFileListVisible = value;
        }
        #endregion ファイル名一覧

        #region チェック
        /// <summary>
        /// チェックされている画像の件数
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasCheckedFiles))]
        [NotifyPropertyChangedFor(nameof(CheckedCountText))]
        [NotifyCanExecuteChangedFor(nameof(ClearChecksCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCheckedCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenImageCompareWindowCommand))]
        [NotifyCanExecuteChangedFor(nameof(CopyCheckedToFolderCommand))]
        [NotifyCanExecuteChangedFor(nameof(MoveCheckedToFolderCommand))]
        public partial int CheckedCount { get; set; } = 0;

        /// <summary>
        /// チェックされている画像が1件以上あるか
        /// </summary>
        public bool HasCheckedFiles => CheckedCount > 0;

        /// <summary>
        /// フッターに表示する、チェックされている画像の件数 (一括削除の対象の件数)
        /// </summary>
        public string CheckedCountText => string.Format(CheckedCountFormat, CheckedCount);


        /// <summary>
        /// 画像の一覧が入れ替わったときに、項目の追加・削除とチェックの変化を受け取るようにする
        /// (フォルダーを開くたびに新しい一覧になるため、チェックはすべて外れた状態になる)
        /// </summary>
        /// <param name="oldValue">前の一覧</param>
        /// <param name="newValue">新しい一覧</param>
        partial void OnFileEntriesChanged(
            ObservableCollection<ImageFileEntry> oldValue,
            ObservableCollection<ImageFileEntry> newValue
        )
        {
            oldValue.CollectionChanged -= OnFileEntriesCollectionChanged;
            foreach (ImageFileEntry entry in oldValue)
            {
                entry.PropertyChanged -= OnFileEntryPropertyChanged;
            }

            newValue.CollectionChanged += OnFileEntriesCollectionChanged;
            foreach (ImageFileEntry entry in newValue)
            {
                entry.PropertyChanged += OnFileEntryPropertyChanged;
            }

            UpdateCheckedCount();
        }


        /// <summary>
        /// 一覧に画像が追加・削除されたときに、チェックの変化の受け取りを付け外しして件数を数え直す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">一覧の変更の情報</param>
        private void OnFileEntriesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems is not null)
            {
                foreach (ImageFileEntry entry in e.OldItems)
                {
                    entry.PropertyChanged -= OnFileEntryPropertyChanged;
                }
            }

            if (e.NewItems is not null)
            {
                foreach (ImageFileEntry entry in e.NewItems)
                {
                    entry.PropertyChanged += OnFileEntryPropertyChanged;
                }
            }

            UpdateCheckedCount();
        }


        /// <summary>
        /// 画像のチェックが切り替わったときに、件数を数え直す
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">変更されたプロパティの情報</param>
        private void OnFileEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ImageFileEntry.IsChecked))
            {
                UpdateCheckedCount();
            }
        }


        /// <summary>
        /// チェックされている画像の件数を数え直す
        /// </summary>
        private void UpdateCheckedCount()
        {
            int count = 0;
            foreach (ImageFileEntry entry in FileEntries)
            {
                if (entry.IsChecked)
                {
                    count++;
                }
            }

            CheckedCount = count;
        }


        /// <summary>
        /// 表示中の画像のチェックを切り替える (Space キー)
        /// </summary>
        public void ToggleCurrentCheck()
        {
            if (_currentIndex >= 0 && _currentIndex < FileEntries.Count)
            {
                ImageFileEntry entry = FileEntries[_currentIndex];
                entry.IsChecked = !entry.IsChecked;
            }
        }


        /// <summary>
        /// 「表示」メニューの「チェックをすべて外す」のコマンド (チェックが1件以上ある場合だけ実行できる)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasCheckedFiles))]
        private void ClearChecks()
        {
            foreach (ImageFileEntry entry in FileEntries)
            {
                entry.IsChecked = false;
            }
        }


        /// <summary>
        /// 「表示」メニューの「すべてチェック」のコマンド (画像が1件以上ある場合だけ実行できる)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private void CheckAll()
        {
            foreach (ImageFileEntry entry in FileEntries)
            {
                entry.IsChecked = true;
            }
        }


        /// <summary>
        /// 「表示」メニューの「チェックを反転」のコマンド (画像が1件以上ある場合だけ実行できる)
        /// チェックした画像のチェックを外し、チェックしていない画像にチェックを付ける
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private void InvertChecks()
        {
            foreach (ImageFileEntry entry in FileEntries)
            {
                entry.IsChecked = !entry.IsChecked;
            }
        }
        #endregion チェック

        #region 並べ替え
        /// <summary>
        /// 画像の一覧の並び順 (別のフォルダーを開いても引き継ぐ。保存して、次回の起動時にも使う)
        /// </summary>
        private FileSortMode _sortMode = FileSortMode.NameAscending;

        /// <summary>
        /// ファイル名一覧の上部に表示する、現在の並び順
        /// </summary>
        [ObservableProperty]
        public partial string SortModeText { get; set; } = SortNameAscendingText;

        /// <summary>
        /// 並べ替えのメニューの「ファイル名 (昇順)」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsSortNameAscending { get; set; } = true;

        /// <summary>
        /// 並べ替えのメニューの「ファイル名 (降順)」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsSortNameDescending { get; set; }

        /// <summary>
        /// 並べ替えのメニューの「チェック済みを先頭」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsSortCheckedFirst { get; set; }

        /// <summary>
        /// 並べ替えのメニューの「撮影日時 (古い順)」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsSortDateTaken { get; set; }

        /// <summary>
        /// 並べ替えのメニューの「撮影日時 (新しい順)」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsSortDateTakenDescending { get; set; }

        /// <summary>
        /// 撮影日時順のために、撮影日時を読み込んでいる最中か
        /// </summary>
        private bool _isLoadingDates = false;

        /// <summary>
        /// 撮影日時を読み込んでいる間に、読み込みと並べ替えをもう一度行う必要が生じたか (画像が追加されたなど)
        /// </summary>
        private bool _isDateSortPending = false;


        /// <summary>
        /// ファイル名一覧の「ファイル名 (昇順)」が選ばれたときのコマンド
        /// </summary>
        [RelayCommand]
        private void SortByNameAscending() => ApplySortMode(FileSortMode.NameAscending);


        /// <summary>
        /// ファイル名一覧の「ファイル名 (降順)」が選ばれたときのコマンド
        /// </summary>
        [RelayCommand]
        private void SortByNameDescending() => ApplySortMode(FileSortMode.NameDescending);


        /// <summary>
        /// ファイル名一覧の「チェック済みを先頭」が選ばれたときのコマンド
        /// チェックを付け外ししても自動では並べ替えないため、もう一度選ぶとその時点のチェックで並べ直す
        /// </summary>
        [RelayCommand]
        private void SortCheckedFirst() => ApplySortMode(FileSortMode.CheckedFirst);


        /// <summary>
        /// ファイル名一覧の「撮影日時 (古い順)」が選ばれたときのコマンド
        /// まだ撮影日時を読み込んでいない画像の撮影日時を読み込んでから並べ替える
        /// </summary>
        [RelayCommand]
        private async Task SortByDateTakenAsync() => await SelectDateSortModeAsync(FileSortMode.DateTaken);


        /// <summary>
        /// ファイル名一覧の「撮影日時 (新しい順)」が選ばれたときのコマンド
        /// まだ撮影日時を読み込んでいない画像の撮影日時を読み込んでから並べ替える
        /// </summary>
        [RelayCommand]
        private async Task SortByDateTakenDescendingAsync() =>
            await SelectDateSortModeAsync(FileSortMode.DateTakenDescending);


        /// <summary>
        /// 撮影日時順 (古い順・新しい順) を選び、撮影日時を読み込んでから並べ替える
        /// </summary>
        /// <param name="mode">撮影日時順の並び順</param>
        private async Task SelectDateSortModeAsync(FileSortMode mode)
        {
            _sortMode = mode;
            _settingsService.SortMode = mode;
            UpdateSortState();
            await RefreshDateSortAsync(true);
        }


        /// <summary>
        /// 現在の並び順が、撮影日時順 (古い順・新しい順) か
        /// </summary>
        private bool IsDateSortMode =>
            _sortMode == FileSortMode.DateTaken || _sortMode == FileSortMode.DateTakenDescending;


        /// <summary>
        /// 撮影日時順のときに、撮影日時を読み込んでいない画像の撮影日時を読み込み、一覧を並べ替える
        /// (撮影日時順を選んだとき・フォルダーの監視や元に戻すで画像が増えたときに呼ぶ。撮影日時順でなければ何もしない)
        /// 読み込み中にもう一度呼ばれた場合は、今の読み込みが終わってから読み込み直す
        /// </summary>
        /// <param name="isSortRequired">
        /// 読み込む画像が無くても並べ替えるか (撮影日時順を選んだときは true。画像が増えたときは、増えた画像の
        /// 撮影日時を読み込んだときだけ並べ替える)
        /// </param>
        private async Task RefreshDateSortAsync(bool isSortRequired)
        {
            if (!IsDateSortMode)
            {
                return;
            }

            if (_isLoadingDates)
            {
                _isDateSortPending = true;
                return;
            }

            _isLoadingDates = true;
            try
            {
                do
                {
                    // 読み込み中に頼まれた分は、読み込む画像が無くても並べ替える
                    isSortRequired |= _isDateSortPending;
                    _isDateSortPending = false;
                    ObservableCollection<ImageFileEntry> entries = FileEntries;

                    // すべて読み込み済みの場合は、既に撮影日時順の位置に入っているため並べ替えない
                    bool hasMissing = false;
                    foreach (ImageFileEntry entry in entries)
                    {
                        hasMissing |= !entry.IsDateTakenLoaded;
                    }

                    if (!hasMissing && !isSortRequired)
                    {
                        continue;
                    }

                    isSortRequired = false;

                    SortModeText = SortDateTakenLoadingText;
                    // 読み込み中に一覧が変わっても困らないよう、読み込む前の一覧を写して渡す
                    List<ImageFileEntry> snapshot = [.. entries];
                    await DateTakenReader.LoadMissingAsync(snapshot);

                    // 読み込み中に撮影日時順以外へ変えた場合は、選んだ並び順のままにする (表示も変えない)
                    // (古い順と新しい順を切り替えた場合は、その時点で選んでいる方で並べ替える)
                    if (!IsDateSortMode)
                    {
                        return;
                    }

                    // 読み込み中に別のフォルダーを開いた場合は、開いたときに読み込むため並べ替えない
                    if (entries == FileEntries)
                    {
                        ApplySortMode(_sortMode);
                    }
                }
                while (_isDateSortPending && IsDateSortMode);
            }
            finally
            {
                _isLoadingDates = false;
                if (IsDateSortMode)
                {
                    UpdateSortState();
                }
            }
        }


        /// <summary>
        /// 撮影日時順のときに、開くフォルダーの画像の撮影日時を、一覧に表示する前に読み込む
        /// (先頭の画像を、撮影日時の最も古い・新しい画像にするため。撮影日時順でなければ何もしない)
        /// </summary>
        /// <param name="entries">開くフォルダーの画像の一覧</param>
        /// <param name="progress">読み込んだ件数を知らせる先 (知らせない場合は null)</param>
        /// <param name="token">取り消しのトークン (取り消されたら、途中で読み込みをやめる)</param>
        private async Task LoadDatesBeforeShowAsync(
            List<ImageFileEntry> entries,
            IProgress<int>? progress = null,
            CancellationToken token = default
        )
        {
            if (!IsDateSortMode)
            {
                return;
            }

            SortModeText = SortDateTakenLoadingText;
            await DateTakenReader.LoadMissingAsync(entries, progress, token);
            if (IsDateSortMode && !_isLoadingDates)
            {
                UpdateSortState();
            }
        }


        /// <summary>
        /// 並び順の表示と並べ替えのメニューのチェックを、現在の並び順に合わせる
        /// </summary>
        private void UpdateSortState()
        {
            SortModeText = _sortMode switch
            {
                FileSortMode.NameDescending => SortNameDescendingText,
                FileSortMode.CheckedFirst => SortCheckedFirstText,
                FileSortMode.DateTaken => SortDateTakenText,
                FileSortMode.DateTakenDescending => SortDateTakenDescendingText,
                _ => SortNameAscendingText,
            };
            IsSortNameAscending = _sortMode == FileSortMode.NameAscending;
            IsSortNameDescending = _sortMode == FileSortMode.NameDescending;
            IsSortCheckedFirst = _sortMode == FileSortMode.CheckedFirst;
            IsSortDateTaken = _sortMode == FileSortMode.DateTaken;
            IsSortDateTakenDescending = _sortMode == FileSortMode.DateTakenDescending;
        }


        /// <summary>
        /// 並び順を変えて一覧を並べ替える (表示中の画像はそのまま表示を続け、番号だけが変わる)
        /// 選んだ並び順は、次回の起動時にも使うため保存する
        /// </summary>
        /// <param name="mode">新しい並び順</param>
        private void ApplySortMode(FileSortMode mode)
        {
            _sortMode = mode;
            _settingsService.SortMode = mode;
            UpdateSortState();

            ObservableCollection<ImageFileEntry> entries = FileEntries;
            ImageFileEntry? current = _currentIndex >= 0 && _currentIndex < entries.Count
                ? entries[_currentIndex]
                : null;

            // 並べ替えの途中は一覧の選択が一時的に動くため、画像を切り替えない
            _isSyncingList = true;
            try
            {
                SortEntries(entries, CompareEntries);
            }
            finally
            {
                _isSyncingList = false;
            }

            if (current is not null)
            {
                _currentIndex = entries.IndexOf(current);
            }

            UpdatePosition();
        }


        /// <summary>
        /// 現在の並び順で比較する
        /// </summary>
        /// <param name="x">比較する項目</param>
        /// <param name="y">比較する項目</param>
        /// <returns>比較結果</returns>
        private int CompareEntries(ImageFileEntry x, ImageFileEntry y)
        {
            switch (_sortMode)
            {
                case FileSortMode.NameDescending:
                    return CompareByName(y, x);

                case FileSortMode.CheckedFirst:
                    if (x.IsChecked != y.IsChecked)
                    {
                        return x.IsChecked ? -1 : 1;
                    }

                    return CompareByName(x, y);

                case FileSortMode.DateTaken:
                    return CompareByDateTaken(x, y, false);

                case FileSortMode.DateTakenDescending:
                    return CompareByDateTaken(x, y, true);

                default:
                    return CompareByName(x, y);
            }
        }


        /// <summary>
        /// 撮影日時の順で比較する (同じ撮影日時はファイル名の昇順。撮影日時が無い画像は、どちらの順でも後ろにファイル名の昇順)
        /// 撮影日時をまだ読み込んでいない画像も、撮影日時が無い画像として扱う
        /// </summary>
        /// <param name="x">比較する項目</param>
        /// <param name="y">比較する項目</param>
        /// <param name="isDescending">新しい順にするか (false の場合は古い順)</param>
        /// <returns>比較結果</returns>
        private static int CompareByDateTaken(ImageFileEntry x, ImageFileEntry y, bool isDescending)
        {
            if (x.DateTaken is DateTimeOffset xDate && y.DateTaken is DateTimeOffset yDate)
            {
                int result = isDescending ? yDate.CompareTo(xDate) : xDate.CompareTo(yDate);
                return result != 0 ? result : CompareByName(x, y);
            }

            if (x.DateTaken.HasValue != y.DateTaken.HasValue)
            {
                return x.DateTaken.HasValue ? -1 : 1;
            }

            return CompareByName(x, y);
        }
        #endregion 並べ替え

        #region テーマ
        /// <summary>
        /// 表示メニューの「Windows の設定に合わせる」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsSystemTheme { get; set; }

        /// <summary>
        /// 表示メニューの「ライト」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsLightTheme { get; set; }

        /// <summary>
        /// 表示メニューの「ダーク」にチェックを付けるか
        /// </summary>
        [ObservableProperty]
        public partial bool IsDarkTheme { get; set; }


        /// <summary>
        /// 表示メニューの「Windows の設定に合わせる」が選ばれたときのコマンド
        /// </summary>
        [RelayCommand]
        private void SelectSystemTheme() => ApplyTheme(AppTheme.System);


        /// <summary>
        /// 表示メニューの「ライト」が選ばれたときのコマンド
        /// </summary>
        [RelayCommand]
        private void SelectLightTheme() => ApplyTheme(AppTheme.Light);


        /// <summary>
        /// 表示メニューの「ダーク」が選ばれたときのコマンド
        /// </summary>
        [RelayCommand]
        private void SelectDarkTheme() => ApplyTheme(AppTheme.Dark);


        /// <summary>
        /// 表示メニューの「次のテーマに切り替え」が押されたとき (Ctrl+Shift+T) のコマンド
        /// Windows の設定に合わせる -> ライト -> ダーク -> Windows の設定に合わせる の順に切り替える
        /// </summary>
        [RelayCommand]
        private void CycleTheme()
        {
            AppTheme next = _themeService.Theme switch
            {
                AppTheme.System => AppTheme.Light,
                AppTheme.Light => AppTheme.Dark,
                _ => AppTheme.System,
            };

            ApplyTheme(next);
        }


        /// <summary>
        /// テーマを切り替え (開いているすべてのウィンドウに反映して保存する)、表示メニューのチェックを合わせる
        /// </summary>
        /// <param name="theme">新しいテーマ</param>
        private void ApplyTheme(AppTheme theme)
        {
            _themeService.SetTheme(theme);
            UpdateThemeChecks();
        }


        /// <summary>
        /// 表示メニューのテーマのチェックを、現在のテーマに合わせる
        /// </summary>
        private void UpdateThemeChecks()
        {
            AppTheme theme = _themeService.Theme;
            IsSystemTheme = theme == AppTheme.System;
            IsLightTheme = theme == AppTheme.Light;
            IsDarkTheme = theme == AppTheme.Dark;
        }
        #endregion テーマ
        #endregion 表示

        #region 比較
        /// <summary>
        /// 現在開いているフォルダー
        /// (フォルダー比較ウィンドウの JPG フォルダーの初期値、Delete での移動先、エクスプローラーで開く機能で使う)
        /// </summary>
        private StorageFolder? _currentFolder;


        /// <summary>
        /// ヘッダーメニューの「フォルダー比較」が押されたとき (Ctrl+K) のコマンド
        /// フォルダー比較ウィンドウを開く (開いているフォルダーがあれば、JPG フォルダーの初期値にする)
        /// </summary>
        [RelayCommand]
        private void OpenCompareWindow() => _windowService.ShowCompareWindow(_currentFolder);


        /// <summary>
        /// ヘッダーメニューの「2枚並べて比較」が押されたとき (Ctrl+D) のコマンド
        /// チェックした2枚の画像を、一覧で上にある方を左にして並べて表示する (2枚チェックしたときだけ実行できる)
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenImageCompareWindow))]
        private void OpenImageCompareWindow()
        {
            List<string> paths = [];
            foreach (ImageFileEntry entry in FileEntries)
            {
                if (entry.IsChecked)
                {
                    paths.Add(entry.Path);
                }
            }

            if (paths.Count != ImageCompareCount)
            {
                return;
            }

            _windowService.ShowImageCompareWindow(paths[0], paths[1]);
        }


        /// <summary>
        /// 2枚並べて比較できるか (チェックした画像がちょうど2枚の場合のみ)
        /// </summary>
        /// <returns>チェックした画像が2枚であれば true</returns>
        private bool CanOpenImageCompareWindow() => CheckedCount == ImageCompareCount;


        /// <summary>
        /// 2枚並べて比較のウィンドウが閉じられたときに、すべての画像のチェックを外す
        /// (「閉じる」・Esc・「左を残す」「右を残す」のどれで閉じても外す。メインウィンドウを閉じるときも呼ばれる)
        /// </summary>
        private void OnImageCompareWindowClosed() => ClearChecks();


        /// <summary>
        /// 2枚並べて比較で「左を残す」「右を残す」が押されたときに、残さない方の画像を delete フォルダーへ移動する
        /// (確認は比較ウィンドウで済んでいる。Delete と同じく、元に戻すの記録を残す)
        /// 比較している間に別のフォルダーを開いた・画像が移動されたなどで一覧に無い場合は、何もしない
        /// </summary>
        /// <param name="path">移動する画像のパス</param>
        private async void OnImageDeleteRequested(string path)
        {
            // 比較のウィンドウを閉じたときにチェックを外すため、ここではチェックの状態を見ずに、パスで探す
            foreach (ImageFileEntry entry in FileEntries)
            {
                if (string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase))
                {
                    await DeleteEntryAsync(entry);
                    return;
                }
            }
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
                RequestedTheme = DialogThemeHelper.GetTheme(App.Window.Content.XamlRoot),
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
        /// 開いているフォルダーの画像ファイルの一覧 (ファイル名一覧にも表示する)
        /// フォルダーを開くたびに新しい一覧に入れ替える
        /// </summary>
        [ObservableProperty]
        public partial ObservableCollection<ImageFileEntry> FileEntries { get; set; } = [];

        /// <summary>
        /// 画像を delete フォルダーへ移動中か (移動中は次の削除を受け付けない)
        /// </summary>
        private bool _isDeleting = false;

        /// <summary>
        /// delete フォルダーへ移動中の画像のパス (削除・一括削除で移動している間だけ入る)
        /// フォルダーの監視が移動を検知しても、一覧からの削除は移動の処理に任せるために使う
        /// </summary>
        private readonly HashSet<string> _deletingPaths = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 表示中の画像の FileEntries 内インデックス (未選択時は -1)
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
        /// <param name="entry">表示する画像ファイルの一覧の項目</param>
        /// <param name="file">表示する画像ファイル</param>
        private async Task LoadImageAsync(ImageFileEntry entry, StorageFile file)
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
            if (!IsCurrentEntry(entry))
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
                ShowImageError(entry);
            }
        }


        /// <summary>
        /// 画像を読み込めなかったときに、前の画像が残ったままにならないよう画像を消し、
        /// どのファイルが読めなかったかを表示する
        /// </summary>
        /// <param name="entry">読み込めなかった画像ファイルの一覧の項目</param>
        private void ShowImageError(ImageFileEntry entry)
        {
            ImageSource = null;
            ImageErrorText = $"{ImageLoadFailedText}\n{entry.Name}";
        }


        /// <summary>
        /// 指定インデックスの画像を選択して画像・メタデータを更新する
        /// 番号の表示とファイル名一覧の選択は、画像の読み込みを待たずにすぐ切り替える
        /// </summary>
        /// <param name="index">FileEntries 内のインデックス</param>
        private async Task SelectFileAtAsync(int index)
        {
            // 範囲外の場合は何もしない
            if (index < 0 || index >= FileEntries.Count)
            {
                return;
            }

            _currentIndex = index;
            ImageFileEntry entry = FileEntries[index];
            UpdatePosition();
            ImagePath = entry.Path;

            // 別の画像に切り替えたときは、読み込むまでの間に前の画像のメタデータが残らないよう、未取得の表示にする
            if (!string.Equals(MetaDataProperties.MetaFileName, entry.Name, StringComparison.Ordinal))
            {
                ClearMetadata();
                MetaDataProperties.MetaFileName = entry.Name;
            }

            // 一覧を取得した後にファイルが移動・削除されている場合があるため、表示するときにファイルを取得する
            StorageFile? file;
            try
            {
                file = await StorageFile.GetFileFromPathAsync(entry.Path);
            }
            catch (Exception)
            {
                file = null;
            }

            // ファイルの取得中に切り替わっていた場合は反映しない
            if (!IsCurrentEntry(entry))
            {
                return;
            }

            if (file is null)
            {
                ShowImageError(entry);
                ClearMetadata();
                MetaDataProperties.MetaFileName = entry.Name;
                return;
            }

            await LoadImageAsync(entry, file);

            // 画像の読み込み中に切り替わっていた場合は、メタデータも更新しない
            if (!IsCurrentEntry(entry))
            {
                return;
            }

            // メタデータを取得できなかった場合も、前の画像の情報が残らないよう未取得の状態に戻す
            try
            {
                await LoadMetadataAsync(entry, file);
            }
            catch (Exception)
            {
                // 読み込み中に別の画像へ切り替わっていた場合は、新しい画像の表示を消さない
                if (IsCurrentEntry(entry))
                {
                    ClearMetadata();
                    MetaDataProperties.MetaFileName = file.Name;
                }
            }
        }


        /// <summary>
        /// 表示中の画像の位置を、フッターの番号とファイル名一覧の選択に反映する
        /// </summary>
        private void UpdatePosition()
        {
            SelectedFileIndex = _currentIndex;
            CurrentNumberText = _currentIndex == NoSelectionIndex ? string.Empty : (_currentIndex + 1).ToString();
        }


        /// <summary>
        /// 画像が無くなったときに、画像表示・番号・パス・メタデータをクリアする
        /// </summary>
        private void ClearSelection()
        {
            _currentIndex = NoSelectionIndex;
            UpdatePosition();
            ImageSource = null;
            ImageErrorText = string.Empty;
            ImagePath = NoImageText;
            ClearMetadata();
        }


        /// <summary>
        /// 指定した項目が、現在選択中の画像かどうかを返す
        /// </summary>
        /// <param name="entry">確認する項目</param>
        /// <returns>現在選択中の画像であれば true</returns>
        private bool IsCurrentEntry(ImageFileEntry entry)
        {
            return _currentIndex != NoSelectionIndex
                && _currentIndex < FileEntries.Count
                && FileEntries[_currentIndex] == entry;
        }


        /// <summary>
        /// 前の画像に移動する (上矢印・左矢印キー)
        /// </summary>
        public async Task SelectPreviousAsync()
        {
            // 先頭の場合はそれ以上戻らない
            if (_currentIndex > 0)
            {
                await SelectFileAtAsync(_currentIndex - 1);
            }
        }


        /// <summary>
        /// 次の画像に移動する (下矢印・右矢印キー)
        /// </summary>
        public async Task SelectNextAsync()
        {
            // 末尾の場合はそれ以上進まない
            if (_currentIndex < FileEntries.Count - 1)
            {
                await SelectFileAtAsync(_currentIndex + 1);
            }
        }


        /// <summary>
        /// 先頭の画像に移動する (Home キー)
        /// </summary>
        public async Task SelectFirstAsync()
        {
            if (FileEntries.Count > 0 && _currentIndex != 0)
            {
                await SelectFileAtAsync(0);
            }
        }


        /// <summary>
        /// 最後の画像に移動する (End キー)
        /// </summary>
        public async Task SelectLastAsync()
        {
            int lastIndex = FileEntries.Count - 1;
            if (lastIndex >= 0 && _currentIndex != lastIndex)
            {
                await SelectFileAtAsync(lastIndex);
            }
        }


        /// <summary>
        /// 入力された番号 (1 始まり) の画像に移動する (フッターの番号入力欄)
        /// 範囲外の番号は先頭・末尾に収め、数値でない場合は何もしない
        /// </summary>
        /// <param name="numberText">入力された番号</param>
        public async Task JumpToNumberAsync(string numberText)
        {
            if (FileEntries.Count == 0 || !int.TryParse(numberText.Trim(), out int number))
            {
                return;
            }

            int index = Math.Clamp(number - 1, 0, FileEntries.Count - 1);
            if (index != _currentIndex)
            {
                await SelectFileAtAsync(index);
            }
        }


        /// <summary>
        /// 現在選択中の画像を、開いているフォルダー内の delete フォルダーへ移動してリストを更新する
        /// (Deleteキー / メニュー)
        /// ゴミ箱には送らず、delete フォルダーに残るため、後から元に戻せる
        /// </summary>
        public async Task DeleteSelectedAsync()
        {
            // 画像が選択されていない場合は何もしない
            if (_currentIndex < 0 || _currentIndex >= FileEntries.Count)
            {
                return;
            }

            await DeleteEntryAsync(FileEntries[_currentIndex]);
        }


        /// <summary>
        /// 指定した画像を、開いているフォルダー内の delete フォルダーへ移動してリストを更新する
        /// (表示中の画像の削除と、2枚並べて比較の「左を残す」「右を残す」で使う)
        /// 表示中の画像を移動した場合は、同じ位置の次の画像 (末尾なら1つ前) を表示する
        /// </summary>
        /// <param name="target">移動する画像 (開いているフォルダーの一覧にある項目)</param>
        private async Task DeleteEntryAsync(ImageFileEntry target)
        {
            // 移動中に再度呼ばれた場合は、同じ画像を二重に処理しないよう受け付けない
            // 元に戻している最中も、戻している画像と重ならないよう受け付けない
            if (_isDeleting || _isUndoing)
            {
                return;
            }

            // 移動先は、画像がある (今開いている) フォルダーの delete フォルダーにする
            // 移動の途中で別のフォルダーを開いても移動先が変わらないよう、最初に取っておく (一括削除と同じ)
            StorageFolder? folder = _currentFolder;

            // フォルダーを開いていない場合や、一覧に無い画像の場合は何もしない
            ObservableCollection<ImageFileEntry> entries = FileEntries;
            if (folder is null || !entries.Contains(target))
            {
                return;
            }

            string originalPath = target.Path;
            string movedPath;

            // 開いているフォルダー内の delete フォルダー (既にあればそのまま使う) へ移動する
            // 同名ファイルが既にある場合は、連番を付けて移動する (上書きしない)
            _isDeleting = true;
            _deletingPaths.Add(originalPath);
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(originalPath);
                StorageFolder deleteFolder = await folder.CreateFolderAsync(
                    DeleteFolderName, CreationCollisionOption.OpenIfExists
                );
                await file.MoveAsync(deleteFolder, file.Name, NameCollisionOption.GenerateUniqueName);

                // 元に戻すときのため、連番が付いた場合も含めた移動後のパスを控える
                movedPath = file.Path;
            }
            catch (Exception)
            {
                // ファイルの取得・フォルダーの作成・移動に失敗した場合 (使用中・書き込み禁止など) は、一覧を変えずに知らせる
                await ShowDialogAsync(DeleteImageTitle, DeleteFailedText, null);
                return;
            }
            finally
            {
                _isDeleting = false;
                _deletingPaths.Clear();
            }

            // 移動中に別のフォルダーを開いていた場合は、新しい一覧を変えない (元に戻す記録も残さない)
            int removedIndex = entries.IndexOf(target);
            if (entries != FileEntries || removedIndex < 0)
            {
                return;
            }

            PushUndo(new DeleteUndoEntry(
                [new MovedFile(originalPath, movedPath)],
                string.Format(UndoSingleFormat, Path.GetFileName(originalPath))
            ));

            // 一覧から取り除く前に表示中の位置を合わせ、ファイル名一覧の選択の変化で画像を切り替えないようにする
            // (移動中に別の画像へ切り替えていた場合は、その画像の表示を続ける)
            bool isCurrentRemoved = removedIndex == _currentIndex;
            if (isCurrentRemoved)
            {
                _currentIndex = NoSelectionIndex;
            }
            else if (removedIndex < _currentIndex)
            {
                _currentIndex--;
            }

            entries.RemoveAt(removedIndex);
            TotalCount = entries.Count;

            if (entries.Count == 0)
            {
                // 画像が無くなった場合は表示をクリアする
                ClearSelection();
            }
            else if (isCurrentRemoved)
            {
                // 同じ位置の次の画像を表示する (末尾を削除した場合は1つ前)
                await SelectFileAtAsync(Math.Min(removedIndex, entries.Count - 1));
            }
            else
            {
                UpdatePosition();
            }
        }


        /// <summary>
        /// メニューから削除を呼び出す RelayCommand ラッパー (画像が1件以上あるときだけ実行できる)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task DeleteAsync() => await DeleteSelectedAsync();


        /// <summary>
        /// チェックした画像を、開いているフォルダー内の delete フォルダーへまとめて移動する
        /// (Ctrl+Delete / フッターの一括削除ボタン / メニュー。チェックが1件以上ある場合だけ実行できる)
        /// 移動前に件数と移動先を確認し、移動できなかった画像は飛ばして続ける
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasCheckedFiles))]
        private async Task DeleteCheckedAsync()
        {
            // 削除・元に戻す処理の最中、フォルダーを開いていない場合は何もしない
            StorageFolder? folder = _currentFolder;
            if (_isDeleting || _isUndoing || folder is null)
            {
                return;
            }

            ObservableCollection<ImageFileEntry> entries = FileEntries;
            List<ImageFileEntry> targets = [];
            foreach (ImageFileEntry entry in entries)
            {
                if (entry.IsChecked)
                {
                    targets.Add(entry);
                }
            }

            if (targets.Count == 0)
            {
                return;
            }

            // 誤操作を防ぐため、件数と移動先を確認する (既定のボタンはキャンセル)
            string confirm = string.Format(
                BulkDeleteConfirmFormat,
                targets.Count,
                Path.Combine(folder.Path, DeleteFolderName)
            );
            if (!await ShowDialogAsync(BulkDeleteTitle, confirm, BulkDeleteButtonLabel))
            {
                return;
            }

            // 確認中にフォルダーを切り替えた・別の削除や元に戻す処理が始まった場合は中止する
            if (entries != FileEntries || _isDeleting || _isUndoing)
            {
                return;
            }

            List<MovedFile> movedFiles = [];
            List<ImageFileEntry> moved = await MoveToDeleteFolderAsync(folder, targets, movedFiles);
            int failedCount = targets.Count - moved.Count;

            // 移動中に別のフォルダーを開いていた場合は、新しい一覧を変えない (元に戻す記録も残さない)
            if (entries == FileEntries)
            {
                RemoveMovedEntries(entries, moved);
                if (movedFiles.Count > 0)
                {
                    PushUndo(new DeleteUndoEntry([.. movedFiles], string.Format(UndoBulkFormat, movedFiles.Count)));
                }
            }

            string result = string.Format(BulkDeleteResultFormat, moved.Count, failedCount);
            await ShowDialogAsync(BulkDeleteTitle, result, null);
        }


        /// <summary>
        /// 画像を delete フォルダー (既にあればそのまま使う) へ移動する
        /// 同名ファイルが既にある場合は連番を付けて移動し (上書きしない)、移動できなかった画像は飛ばす
        /// </summary>
        /// <param name="folder">開いているフォルダー</param>
        /// <param name="targets">移動する画像</param>
        /// <param name="movedFiles">移動したファイルの移動前・移動後のパスを追加するリスト (元に戻すときに使う)</param>
        /// <returns>移動できた画像</returns>
        private async Task<List<ImageFileEntry>> MoveToDeleteFolderAsync(
            StorageFolder folder,
            List<ImageFileEntry> targets,
            List<MovedFile> movedFiles
        )
        {
            List<ImageFileEntry> moved = [];

            // フォルダーの監視が移動を検知しても、一覧からはこの処理の後でまとめて外す
            _isDeleting = true;
            foreach (ImageFileEntry entry in targets)
            {
                _deletingPaths.Add(entry.Path);
            }

            try
            {
                StorageFolder deleteFolder = await folder.CreateFolderAsync(
                    DeleteFolderName, CreationCollisionOption.OpenIfExists
                );
                foreach (ImageFileEntry entry in targets)
                {
                    try
                    {
                        string originalPath = entry.Path;
                        StorageFile file = await StorageFile.GetFileFromPathAsync(originalPath);
                        await file.MoveAsync(deleteFolder, file.Name, NameCollisionOption.GenerateUniqueName);
                        moved.Add(entry);
                        movedFiles.Add(new MovedFile(originalPath, file.Path));
                    }
                    catch (Exception)
                    {
                        // 使用中などで移動できなかった画像は、一覧とチェックに残して続ける
                    }
                }
            }
            catch (Exception)
            {
                // delete フォルダーを作成できなかった場合は、すべて移動できなかったものとして扱う
            }
            finally
            {
                _isDeleting = false;
                _deletingPaths.Clear();
            }

            return moved;
        }


        /// <summary>
        /// 移動した画像を一覧から外し、表示中の画像を合わせる
        /// 表示中の画像を移動した場合は、残った画像のうちその位置の次の画像 (最後なら前の画像) を表示する
        /// </summary>
        /// <param name="entries">画像の一覧</param>
        /// <param name="moved">移動した画像</param>
        private void RemoveMovedEntries(ObservableCollection<ImageFileEntry> entries, List<ImageFileEntry> moved)
        {
            if (moved.Count == 0)
            {
                return;
            }

            ImageFileEntry? current = _currentIndex >= 0 && _currentIndex < entries.Count
                ? entries[_currentIndex]
                : null;
            int nextIndex = NoSelectionIndex;

            // 外す途中は一覧の選択が一時的に動くため、画像を切り替えない
            _isSyncingList = true;
            try
            {
                foreach (ImageFileEntry entry in moved)
                {
                    int index = entries.IndexOf(entry);
                    if (index < 0)
                    {
                        continue;
                    }

                    if (entry == current)
                    {
                        nextIndex = index;
                        current = null;
                    }
                    else if (nextIndex != NoSelectionIndex && index < nextIndex)
                    {
                        nextIndex--;
                    }

                    entries.RemoveAt(index);
                }
            }
            finally
            {
                _isSyncingList = false;
            }

            TotalCount = entries.Count;

            // 自分で移動した結果なので、画像が無くなっても空のフォルダーのエラーは表示しない
            ShowAfterFolderChanges(entries, current, false, nextIndex, false);
        }
        #endregion 画像表示

        #region 元に戻す
        /// <summary>
        /// 削除・一括削除の記録 (末尾が最新。開いているフォルダーで行った分だけを、MaxUndoCount 回分まで持つ)
        /// </summary>
        private readonly List<DeleteUndoEntry> _undoEntries = [];

        /// <summary>
        /// 削除を元に戻している最中か (戻している間は、削除・一括削除を受け付けない)
        /// </summary>
        private bool _isUndoing = false;

        /// <summary>
        /// ファイルメニューに表示する、元に戻す操作の文言 (何を元に戻すかを示す)
        /// </summary>
        [ObservableProperty]
        public partial string UndoMenuText { get; set; } = UndoText;


        /// <summary>
        /// 削除・一括削除の記録を追加する (古い記録は MaxUndoCount 回分を超えた分から消す)
        /// </summary>
        /// <param name="entry">追加する記録</param>
        private void PushUndo(DeleteUndoEntry entry)
        {
            _undoEntries.Add(entry);
            if (_undoEntries.Count > MaxUndoCount)
            {
                _undoEntries.RemoveAt(0);
            }

            UpdateUndoState();
        }


        /// <summary>
        /// 削除・一括削除の記録をすべて消す (別のフォルダーを開いたとき)
        /// </summary>
        private void ClearUndo()
        {
            _undoEntries.Clear();
            UpdateUndoState();
        }


        /// <summary>
        /// メニューの文言と、元に戻すコマンドを実行できるかを、記録に合わせて更新する
        /// </summary>
        private void UpdateUndoState()
        {
            UndoMenuText = _undoEntries.Count > 0 ? _undoEntries[^1].Description : UndoText;
            UndoDeleteCommand.NotifyCanExecuteChanged();
        }


        /// <summary>
        /// 元に戻せるか (削除・一括削除の記録があり、元に戻す処理の最中でない場合)
        /// </summary>
        /// <returns>元に戻せる場合は true</returns>
        private bool CanUndoDelete() => _undoEntries.Count > 0 && !_isUndoing;


        /// <summary>
        /// ファイルメニューの「元に戻す」、Ctrl+Z のコマンド
        /// 最後に行った削除・一括削除で delete フォルダーへ移動したファイルを、元の場所・元の名前に戻す
        /// 戻せなかったファイルがあった場合だけ、結果をダイアログで知らせる
        /// (同じ名前があって戻さなかったファイルは記録に残し、見つからない・使用中などのファイルは記録から消す)
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanUndoDelete))]
        private async Task UndoDeleteAsync()
        {
            // 削除の処理中は、移動中の画像と重ならないよう受け付けない
            StorageFolder? folder = _currentFolder;
            if (!CanUndoDelete() || _isDeleting || folder is null)
            {
                return;
            }

            // いったん記録から外し、同じ名前があって戻さなかったファイルだけを後で記録に戻す
            DeleteUndoEntry undo = _undoEntries[^1];
            _undoEntries.RemoveAt(_undoEntries.Count - 1);

            ObservableCollection<ImageFileEntry> entries = FileEntries;
            List<string> restoredPaths = [];
            List<MovedFile> conflictFiles = [];
            int failedCount = 0;

            _isUndoing = true;
            UpdateUndoState();
            try
            {
                foreach (MovedFile movedFile in undo.Files)
                {
                    RestoreResult result = await RestoreFileAsync(folder, movedFile);
                    if (result == RestoreResult.Restored)
                    {
                        restoredPaths.Add(movedFile.OriginalPath);
                    }
                    else if (result == RestoreResult.NameConflict)
                    {
                        conflictFiles.Add(movedFile);
                    }
                    else
                    {
                        // delete フォルダーに見つからない・使用中などは、何度試しても戻せない場合が多いため記録から消す
                        failedCount++;
                    }
                }
            }
            finally
            {
                _isUndoing = false;
            }

            // 戻している間に別のフォルダーを開いていた場合は、新しい一覧を変えない (記録も戻さない)
            if (entries == FileEntries)
            {
                RequeueConflictFiles(undo, conflictFiles);
                await ShowRestoredEntriesAsync(entries, restoredPaths);
            }

            UpdateUndoState();

            if (conflictFiles.Count > 0 || failedCount > 0)
            {
                string message = string.Format(UndoResultFormat, restoredPaths.Count, conflictFiles.Count, failedCount);
                if (conflictFiles.Count > 0)
                {
                    message += "\n\n" + UndoConflictHintText;
                }

                await ShowDialogAsync(UndoText, message, null);
            }
        }


        /// <summary>
        /// 元の場所に同じ名前のファイルがあって戻さなかったファイルを、記録に戻す
        /// 同じ名前のファイルを移動・削除してから、もう一度元に戻せるようにする
        /// </summary>
        /// <param name="undo">元に戻そうとした記録</param>
        /// <param name="conflictFiles">同じ名前のファイルがあって戻さなかったファイル</param>
        private void RequeueConflictFiles(DeleteUndoEntry undo, List<MovedFile> conflictFiles)
        {
            if (conflictFiles.Count == 0)
            {
                return;
            }

            // すべて戻さなかった場合は、メニューの文言も含めて元の記録のまま戻す
            if (conflictFiles.Count == undo.Files.Length)
            {
                _undoEntries.Add(undo);
                return;
            }

            _undoEntries.Add(new DeleteUndoEntry(
                [.. conflictFiles],
                string.Format(UndoBulkFormat, conflictFiles.Count)
            ));
        }


        /// <summary>
        /// delete フォルダーへ移動したファイルを、元の場所・元の名前に戻す
        /// 元の場所に同じ名前のファイルがある場合は、上書きも名前の変更もせずに戻さない
        /// </summary>
        /// <param name="folder">元の場所 (開いているフォルダー)</param>
        /// <param name="movedFile">移動したファイルの記録</param>
        /// <returns>ファイル1件分の結果</returns>
        private static async Task<RestoreResult> RestoreFileAsync(StorageFolder folder, MovedFile movedFile)
        {
            if (File.Exists(movedFile.OriginalPath))
            {
                return RestoreResult.NameConflict;
            }

            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(movedFile.MovedPath);
                await file.MoveAsync(
                    folder,
                    Path.GetFileName(movedFile.OriginalPath),
                    NameCollisionOption.FailIfExists
                );
                return RestoreResult.Restored;
            }
            catch (Exception)
            {
                // 確認した後に、元の場所へ同じ名前のファイルが置かれた場合も上書きしない
                return File.Exists(movedFile.OriginalPath) ? RestoreResult.NameConflict : RestoreResult.Failed;
            }
        }


        /// <summary>
        /// 元に戻した画像を、選んでいる並び順の正しい位置に入れ、そのうち一覧で最も上にある画像を表示する
        /// フォルダーの監視が先に一覧へ入れていた場合は、入れ直さない
        /// </summary>
        /// <param name="entries">画像の一覧</param>
        /// <param name="restoredPaths">元に戻した画像のパス</param>
        private async Task ShowRestoredEntriesAsync(
            ObservableCollection<ImageFileEntry> entries,
            List<string> restoredPaths
        )
        {
            if (restoredPaths.Count == 0)
            {
                return;
            }

            Dictionary<string, ImageFileEntry> entriesByPath = new(StringComparer.OrdinalIgnoreCase);
            foreach (ImageFileEntry entry in entries)
            {
                entriesByPath[entry.Path] = entry;
            }

            ImageFileEntry? current = _currentIndex >= 0 && _currentIndex < entries.Count
                ? entries[_currentIndex]
                : null;
            List<ImageFileEntry> restoredEntries = [];

            // 入れる途中は一覧の選択が一時的に動くため、画像を切り替えない
            _isSyncingList = true;
            try
            {
                foreach (string path in restoredPaths)
                {
                    if (!entriesByPath.TryGetValue(path, out ImageFileEntry? entry))
                    {
                        entry = new ImageFileEntry(path);
                        InsertSorted(entries, entry);
                        entriesByPath[path] = entry;
                    }

                    restoredEntries.Add(entry);
                }
            }
            finally
            {
                _isSyncingList = false;
            }

            TotalCount = entries.Count;
            if (current is not null)
            {
                _currentIndex = entries.IndexOf(current);
            }

            int index = entries.Count;
            foreach (ImageFileEntry entry in restoredEntries)
            {
                index = Math.Min(index, entries.IndexOf(entry));
            }

            await SelectFileAtAsync(index);

            // 撮影日時順の場合は、戻した画像の撮影日時を読み込んで並べ直す (表示中の画像はそのまま)
            await RefreshDateSortAsync(false);
        }
        #endregion 元に戻す

        #region チェックした画像のコピー・移動
        /// <summary>
        /// ファイルメニュー・右クリックメニューの「チェックした画像をコピー」のコマンド (チェックが1件以上ある場合だけ実行できる)
        /// 選んだフォルダーへ、チェックした画像をコピーする (チェックはそのまま残す)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasCheckedFiles))]
        private async Task CopyCheckedToFolderAsync() => await TransferCheckedAsync(false);


        /// <summary>
        /// ファイルメニュー・右クリックメニューの「チェックした画像を移動」のコマンド (チェックが1件以上ある場合だけ実行できる)
        /// 選んだフォルダーへ、チェックした画像を移動して一覧から外す (元に戻すの対象にはならない)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasCheckedFiles))]
        private async Task MoveCheckedToFolderAsync() => await TransferCheckedAsync(true);


        /// <summary>
        /// チェックした画像を、フォルダー選択ダイアログで選んだフォルダーへコピー・移動し、結果をダイアログで知らせる
        /// 同名ファイルがある場合は連番を付け (上書きしない)、コピー・移動できなかった画像は飛ばして続ける
        /// 開いているフォルダーと同じフォルダーは選べない
        /// </summary>
        /// <param name="isMove">移動する場合は true (コピーする場合は false)</param>
        private async Task TransferCheckedAsync(bool isMove)
        {
            // 削除・元に戻す処理の最中、フォルダーを開いていない場合は何もしない
            StorageFolder? folder = _currentFolder;
            if (_isDeleting || _isUndoing || folder is null)
            {
                return;
            }

            ObservableCollection<ImageFileEntry> entries = FileEntries;
            List<ImageFileEntry> targets = [];
            foreach (ImageFileEntry entry in entries)
            {
                if (entry.IsChecked)
                {
                    targets.Add(entry);
                }
            }

            if (targets.Count == 0)
            {
                return;
            }

            string title = isMove ? MoveCheckedTitle : CopyCheckedTitle;
            StorageFolder? destination = await PickDestinationFolderAsync();
            if (destination is null)
            {
                return;
            }

            bool isSameFolder = string.Equals(
                Path.TrimEndingDirectorySeparator(destination.Path),
                Path.TrimEndingDirectorySeparator(folder.Path),
                StringComparison.OrdinalIgnoreCase
            );
            if (isSameFolder)
            {
                await ShowDialogAsync(title, SameFolderSelectedText, null);
                return;
            }

            // 選んでいる間にフォルダーを切り替えた・別の削除や元に戻す処理が始まった場合は中止する
            if (entries != FileEntries || _isDeleting || _isUndoing)
            {
                return;
            }

            List<ImageFileEntry> done = await TransferFilesAsync(targets, destination, isMove);

            // 移動中に別のフォルダーを開いていた場合は、新しい一覧を変えない
            if (isMove && entries == FileEntries)
            {
                RemoveMovedEntries(entries, done);
            }

            string format = isMove ? MoveCheckedResultFormat : CopyCheckedResultFormat;
            string result = string.Format(format, done.Count, targets.Count - done.Count, destination.Path);
            await ShowDialogAsync(title, result, null);
        }


        /// <summary>
        /// 画像をフォルダーへコピー・移動する (同名ファイルがある場合は連番を付け、できなかった画像は飛ばす)
        /// 移動する場合は、フォルダーの監視が移動を検知しても、一覧からは移動の後でまとめて外す
        /// </summary>
        /// <param name="targets">コピー・移動する画像</param>
        /// <param name="destination">コピー・移動先のフォルダー</param>
        /// <param name="isMove">移動する場合は true (コピーする場合は false)</param>
        /// <returns>コピー・移動できた画像</returns>
        private async Task<List<ImageFileEntry>> TransferFilesAsync(
            List<ImageFileEntry> targets,
            StorageFolder destination,
            bool isMove
        )
        {
            List<ImageFileEntry> done = [];
            if (isMove)
            {
                _isDeleting = true;
                foreach (ImageFileEntry entry in targets)
                {
                    _deletingPaths.Add(entry.Path);
                }
            }

            try
            {
                foreach (ImageFileEntry entry in targets)
                {
                    try
                    {
                        StorageFile file = await StorageFile.GetFileFromPathAsync(entry.Path);
                        if (isMove)
                        {
                            await file.MoveAsync(destination, file.Name, NameCollisionOption.GenerateUniqueName);
                        }
                        else
                        {
                            await file.CopyAsync(destination, file.Name, NameCollisionOption.GenerateUniqueName);
                        }

                        done.Add(entry);
                    }
                    catch (Exception)
                    {
                        // 使用中・見つからない・書き込めないなどでできなかった画像は、一覧とチェックに残して続ける
                    }
                }
            }
            finally
            {
                if (isMove)
                {
                    _isDeleting = false;
                    _deletingPaths.Clear();
                }
            }

            return done;
        }


        /// <summary>
        /// コピー・移動先のフォルダーを選ぶダイアログを表示する (初期位置はピクチャーライブラリ)
        /// </summary>
        /// <returns>選んだフォルダー (キャンセル時は null)</returns>
        private static async Task<StorageFolder?> PickDestinationFolderAsync()
        {
            FolderPicker picker = new();
            picker.FileTypeFilter.Add(FolderPickerFilterAll);
            picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;

            // WinUI 3 では InitializeWithWindow が必要
            WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);

            return await picker.PickSingleFolderAsync();
        }
        #endregion チェックした画像のコピー・移動

        #region CSV出力
        /// <summary>
        /// CSV への出力を取り消すためのトークン元 (出力中でなければ null)
        /// </summary>
        private CancellationTokenSource? _exportCts;

        /// <summary>
        /// メタデータを CSV に出力中か (出力中はフッターに進み具合と「キャンセル」を表示する)
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ExportMetadataCsvCommand))]
        public partial bool IsExporting { get; set; } = false;

        /// <summary>
        /// 出力中にフッターに表示する進み具合
        /// </summary>
        [ObservableProperty]
        public partial string ExportProgressText { get; set; } = string.Empty;


        /// <summary>
        /// ファイルメニューの「メタデータを CSV に出力」、Ctrl+E のコマンド
        /// チェックした画像があればチェックした画像を、無ければすべての画像を、ファイル名一覧の並び順で出力する
        /// 読み込めなかった画像は、ファイル名とフォルダーだけの行にして続ける
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExportMetadataCsv))]
        private async Task ExportMetadataCsvAsync()
        {
            StorageFolder? folder = _currentFolder;
            if (IsExporting || folder is null || FileEntries.Count == 0)
            {
                return;
            }

            List<string> paths = GetExportPaths();
            StorageFile? file = await PickCsvFileAsync(folder);
            if (file is null)
            {
                return;
            }

            using CancellationTokenSource cts = new();
            _exportCts = cts;
            IsExporting = true;

            List<ImageMetadata> rows = [];
            int failedCount = 0;
            bool isSaved = false;
            try
            {
                failedCount = await ReadMetadataAsync(paths, rows, cts.Token);
                if (!cts.IsCancellationRequested)
                {
                    await WriteCsvAsync(file, MetadataCsvWriter.Build(rows));
                    isSaved = true;
                }
            }
            catch (Exception)
            {
                isSaved = false;
            }
            finally
            {
                _exportCts = null;
                IsExporting = false;
                ExportProgressText = string.Empty;
            }

            if (cts.IsCancellationRequested)
            {
                await DeleteIfEmptyAsync(file);
                await ShowDialogAsync(ExportTitle, ExportCancelledText, null);
                return;
            }

            if (!isSaved)
            {
                await ShowDialogAsync(ExportTitle, ExportFailedText, null);
                return;
            }

            string message = failedCount > 0
                ? string.Format(ExportResultWithFailureFormat, rows.Count, failedCount, file.Path)
                : string.Format(ExportResultFormat, rows.Count, file.Path);
            await ShowDialogAsync(ExportTitle, message, null);
        }


        /// <summary>
        /// CSV に出力できるか (画像があり、出力中でない場合)
        /// </summary>
        /// <returns>出力できる場合は true</returns>
        private bool CanExportMetadataCsv() => HasFiles && !IsExporting;


        /// <summary>
        /// フッターの「キャンセル」が押されたときのコマンド
        /// CSV への出力を取り消す (読み込み済みの分も保存しない)
        /// </summary>
        [RelayCommand]
        private void CancelExport() => _exportCts?.Cancel();


        /// <summary>
        /// 出力する画像のパスを、ファイル名一覧の並び順で集める
        /// チェックした画像があればチェックした画像だけ、無ければすべての画像を対象にする
        /// </summary>
        /// <returns>出力する画像のパス</returns>
        private List<string> GetExportPaths()
        {
            List<string> paths = [];
            foreach (ImageFileEntry entry in FileEntries)
            {
                if (CheckedCount == 0 || entry.IsChecked)
                {
                    paths.Add(entry.Path);
                }
            }

            return paths;
        }


        /// <summary>
        /// 保存ダイアログを表示して、CSV の保存先を選ぶ (初期のファイル名は「フォルダー名_metadata.csv」)
        /// </summary>
        /// <param name="folder">開いているフォルダー</param>
        /// <returns>保存先のファイル (キャンセル時は null)</returns>
        private static async Task<StorageFile?> PickCsvFileAsync(StorageFolder folder)
        {
            FileSavePicker picker = new();
            picker.FileTypeChoices.Add(CsvFileTypeLabel, (string[])[CsvFileExtension]);
            picker.SuggestedFileName = string.Format(CsvFileNameFormat, folder.Name);
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;

            // WinUI 3 では InitializeWithWindow が必要
            WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);

            return await picker.PickSaveFileAsync();
        }


        /// <summary>
        /// 画像のメタデータを順に読み込み、フッターに進み具合を表示する
        /// 読み込めなかった画像は、ファイル名とフォルダーだけのメタデータにする
        /// </summary>
        /// <param name="paths">読み込む画像のパス</param>
        /// <param name="rows">読み込んだメタデータを追加するリスト</param>
        /// <param name="token">取り消しのトークン (取り消されたら途中で終える)</param>
        /// <returns>読み込めなかった画像の件数</returns>
        private async Task<int> ReadMetadataAsync(
            List<string> paths,
            List<ImageMetadata> rows,
            CancellationToken token
        )
        {
            int failedCount = 0;
            for (int i = 0; i < paths.Count; i++)
            {
                if (token.IsCancellationRequested)
                {
                    break;
                }

                ExportProgressText = string.Format(ExportProgressFormat, i + 1, paths.Count);
                try
                {
                    StorageFile file = await StorageFile.GetFileFromPathAsync(paths[i]);
                    rows.Add(await ImageMetadataReader.ReadAsync(file));
                }
                catch (Exception)
                {
                    rows.Add(ImageMetadata.CreateEmpty(paths[i]));
                    failedCount++;
                }
            }

            return failedCount;
        }


        /// <summary>
        /// CSV の文字列を、Excel で開いても文字化けしないよう UTF-8 (BOM 付き) で書き込む
        /// </summary>
        /// <param name="file">保存先のファイル</param>
        /// <param name="csv">CSV の文字列</param>
        private static async Task WriteCsvAsync(StorageFile file, string csv)
        {
            UTF8Encoding encoding = new(true);
            byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes(csv)];
            await FileIO.WriteBytesAsync(file, bytes);
        }


        /// <summary>
        /// 出力を取り消したときに、保存ダイアログで作られた空のファイルを消す
        /// 既にあるファイルに上書きしようとしていた場合 (中身がある場合) は、そのまま残す
        /// </summary>
        /// <param name="file">保存先のファイル</param>
        private static async Task DeleteIfEmptyAsync(StorageFile file)
        {
            try
            {
                BasicProperties props = await file.GetBasicPropertiesAsync();
                if (props.Size == 0)
                {
                    await file.DeleteAsync(StorageDeleteOption.PermanentDelete);
                }
            }
            catch (Exception)
            {
                // 消せなかった場合は、空のファイルが残るだけなので何もしない
            }
        }
        #endregion CSV出力

        #region フォルダー監視
        /// <summary>
        /// フォルダーの監視の通知を UI スレッドで受け取るための DispatcherQueue (UI スレッドで作成される)
        /// Windows.System (Launcher 用) にも同名の型があるため、完全修飾名で書く
        /// </summary>
        private readonly Microsoft.UI.Dispatching.DispatcherQueue _dispatcherQueue =
            Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();

        /// <summary>
        /// 開いているフォルダーの監視 (監視できない場合・フォルダーを開いていない場合は null)
        /// </summary>
        private FolderWatcher? _folderWatcher;

        /// <summary>
        /// フォルダーの監視で一覧を更新中か (更新中はファイル名一覧の選択の変化で画像を切り替えない)
        /// </summary>
        private bool _isSyncingList = false;


        /// <summary>
        /// 指定したフォルダーの監視を作成する (変更の反映は StartWatching で始める)
        /// </summary>
        /// <param name="folderPath">監視するフォルダーのパス</param>
        /// <returns>フォルダーの監視 (監視できないフォルダーの場合は null)</returns>
        private FolderWatcher? CreateFolderWatcher(string folderPath)
        {
            try
            {
                return new FolderWatcher(folderPath, _dispatcherQueue);
            }
            catch (Exception)
            {
                // 監視できない場所 (一部のネットワークフォルダーなど) は、自動反映なしで開く
                return null;
            }
        }


        /// <summary>
        /// 前のフォルダーの監視を終了し、指定した監視の変更を一覧へ反映し始める
        /// </summary>
        /// <param name="watcher">開いたフォルダーの監視 (監視できない場合は null)</param>
        private void StartWatching(FolderWatcher? watcher)
        {
            StopWatching();
            _folderWatcher = watcher;
            if (watcher is null)
            {
                return;
            }

            watcher.ChangesDetected += OnFolderChangesDetected;
            watcher.ResyncRequested += OnFolderResyncRequested;
            watcher.Activate();
        }


        /// <summary>
        /// フォルダーの監視を終了する (フォルダーを切り替えたとき・アプリの終了時)
        /// </summary>
        public void StopWatching()
        {
            if (_folderWatcher is null)
            {
                return;
            }

            _folderWatcher.ChangesDetected -= OnFolderChangesDetected;
            _folderWatcher.ResyncRequested -= OnFolderResyncRequested;
            _folderWatcher.Dispose();
            _folderWatcher = null;
        }


        /// <summary>
        /// フォルダーの変更 (一定時間分をまとめたもの) を一覧へ反映する
        /// 同じファイルへの連続した変更 (A → 一時的な名前 → B など) は、最終的なリネームとしてまとめる
        /// </summary>
        /// <param name="watcher">変更を検知した監視</param>
        /// <param name="changes">届いた順の変更</param>
        private void OnFolderChangesDetected(FolderWatcher watcher, IReadOnlyList<FolderChange> changes)
        {
            // 既に切り替えた前のフォルダーの変更は反映しない
            if (watcher != _folderWatcher)
            {
                return;
            }

            // 変更のあったパスと、リネームの「変更後のパス → 最初の名前」の対応を集める
            HashSet<string> touchedPaths = new(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> originalPaths = new(StringComparer.OrdinalIgnoreCase);
            foreach (FolderChange change in changes)
            {
                touchedPaths.Add(change.FullPath);
                if (change.ChangeType == WatcherChangeTypes.Renamed && change.OldFullPath is not null)
                {
                    touchedPaths.Add(change.OldFullPath);
                    string original = originalPaths.TryGetValue(change.OldFullPath, out string? earlier)
                        ? earlier
                        : change.OldFullPath;
                    originalPaths.Remove(change.OldFullPath);

                    // 変更後のパスは、大文字小文字を実際のファイル名に合わせるため入れ直す
                    originalPaths.Remove(change.FullPath);
                    originalPaths[change.FullPath] = original;
                }
                else if (change.ChangeType == WatcherChangeTypes.Deleted)
                {
                    originalPaths.Remove(change.FullPath);
                }
            }

            List<(string Original, string Final)> renames = [];
            foreach (KeyValuePair<string, string> pair in originalPaths)
            {
                renames.Add((pair.Value, pair.Key));
            }

            // 反映する直前に、実際にファイルがあるかを確かめる
            ApplyFolderChanges(touchedPaths, renames, IsTargetFile);
        }


        /// <summary>
        /// 監視で通知を取りこぼした可能性があるときに、一覧を取得し直して差分を反映する
        /// 表示中の画像が残っていれば、その画像の表示を続ける
        /// </summary>
        /// <param name="watcher">再取得を依頼した監視</param>
        private async void OnFolderResyncRequested(FolderWatcher watcher)
        {
            StorageFolder? folder = _currentFolder;
            if (watcher != _folderWatcher || folder is null)
            {
                return;
            }

            // 取得中にフォルダーを切り替えた場合や、フォルダーを読み込めない場合は何もしない
            await SyncWithFolderAsync(folder, () => watcher == _folderWatcher);
        }


        /// <summary>
        /// フォルダーの変更を一覧へ反映する (リネーム → 並べ替え → 削除 → 追加 の順)
        /// 自分の操作 (Delete・比較・リネーム) による変更も届くため、何度反映しても同じ結果になるようにする
        /// (既に一覧にあるファイルの追加・一覧に無いファイルの削除は無視する)
        /// </summary>
        /// <param name="touchedPaths">変更のあったパス</param>
        /// <param name="renames">リネーム (最初の名前 → 最終的な名前)</param>
        /// <param name="isPresent">パスのファイルが、一覧に含めるべき画像として存在するか</param>
        private void ApplyFolderChanges(
            IReadOnlyCollection<string> touchedPaths,
            IReadOnlyList<(string Original, string Final)> renames,
            Func<string, bool> isPresent
        )
        {
            ObservableCollection<ImageFileEntry> entries = FileEntries;
            bool hadEntries = entries.Count > 0;
            ImageFileEntry? current = _currentIndex >= 0 && _currentIndex < entries.Count
                ? entries[_currentIndex]
                : null;

            Dictionary<string, ImageFileEntry> entriesByPath = new(StringComparer.OrdinalIgnoreCase);
            foreach (ImageFileEntry entry in entries)
            {
                entriesByPath[entry.Path] = entry;
            }

            // 表示中の画像が消えたときに、次に表示する画像の位置 (消えていなければ -1)
            int nextIndex = NoSelectionIndex;
            bool isChanged = false;
            bool isCurrentRenamed = false;

            _isSyncingList = true;
            try
            {
                isChanged |= ApplyRenames(entries, entriesByPath, renames, isPresent, current, out isCurrentRenamed);

                // 削除: 一覧にあり、実際には無くなっているファイルを取り除く
                foreach (string path in touchedPaths)
                {
                    if (!entriesByPath.TryGetValue(path, out ImageFileEntry? entry)
                        || isPresent(path)
                        || IsDeletingByUser(path))
                    {
                        continue;
                    }

                    int index = entries.IndexOf(entry);
                    if (entry == current)
                    {
                        nextIndex = index;
                        current = null;
                    }
                    else if (nextIndex != NoSelectionIndex && index < nextIndex)
                    {
                        nextIndex--;
                    }

                    entries.RemoveAt(index);
                    entriesByPath.Remove(path);
                    isChanged = true;
                }

                // 追加: 一覧に無く、実際にあるファイルをファイル名順の位置に入れる
                foreach (string path in touchedPaths)
                {
                    if (entriesByPath.ContainsKey(path) || !isPresent(path))
                    {
                        continue;
                    }

                    ImageFileEntry entry = new(path);
                    int index = InsertSorted(entries, entry);
                    if (nextIndex != NoSelectionIndex && index <= nextIndex)
                    {
                        nextIndex++;
                    }

                    entriesByPath[path] = entry;
                    isChanged = true;
                }
            }
            finally
            {
                _isSyncingList = false;
            }

            if (!isChanged)
            {
                return;
            }

            TotalCount = entries.Count;
            ShowAfterFolderChanges(entries, current, isCurrentRenamed, nextIndex, hadEntries);

            // 撮影日時順の場合は、追加された画像の撮影日時を読み込んで並べ直す (撮影日時が分かるまでは最後に入る)
            _ = RefreshDateSortAsync(false);
        }


        /// <summary>
        /// リネームを一覧へ反映し、並び順が変わった画像を正しい位置へ移動する
        /// 名前の入れ替え (A ⇔ B) にも対応できるよう、リネーム元をすべて外してから、リネーム先を付け直す
        /// </summary>
        /// <param name="entries">画像の一覧</param>
        /// <param name="entriesByPath">パスから一覧の項目を引く対応 (反映に合わせて更新する)</param>
        /// <param name="renames">リネーム (最初の名前 → 最終的な名前)</param>
        /// <param name="isPresent">パスのファイルが、一覧に含めるべき画像として存在するか</param>
        /// <param name="current">表示中の画像 (未選択の場合は null)</param>
        /// <param name="isCurrentRenamed">表示中の画像がリネームされたか</param>
        /// <returns>一覧を変更した場合は true</returns>
        private bool ApplyRenames(
            ObservableCollection<ImageFileEntry> entries,
            Dictionary<string, ImageFileEntry> entriesByPath,
            IReadOnlyList<(string Original, string Final)> renames,
            Func<string, bool> isPresent,
            ImageFileEntry? current,
            out bool isCurrentRenamed
        )
        {
            isCurrentRenamed = false;

            // 一覧にある画像のうち、リネーム先が一覧に含めるべき画像として存在するものを対象にする
            List<(ImageFileEntry Entry, string Original, string Final)> targets = [];
            HashSet<ImageFileEntry> targetEntries = [];
            foreach ((string original, string final) in renames)
            {
                if (!string.Equals(original, final, StringComparison.Ordinal)
                    && entriesByPath.TryGetValue(original, out ImageFileEntry? entry)
                    && isPresent(final)
                    && targetEntries.Add(entry))
                {
                    targets.Add((entry, original, final));
                }
            }

            if (targets.Count == 0)
            {
                return false;
            }

            foreach ((ImageFileEntry Entry, string Original, string Final) target in targets)
            {
                entriesByPath.Remove(target.Original);
            }

            List<ImageFileEntry> renamedEntries = [];
            foreach ((ImageFileEntry entry, string original, string final) in targets)
            {
                // リネーム先が別の項目として一覧にある場合は差し替えず、後の削除・追加で整合させる
                if (entriesByPath.ContainsKey(final))
                {
                    entriesByPath[original] = entry;
                    continue;
                }

                entry.Rename(final);
                entriesByPath[final] = entry;
                renamedEntries.Add(entry);
                isCurrentRenamed |= entry == current;
            }

            // 名前の変わった画像だけを、現在の並び順の正しい位置へ移す
            // (一覧全体は並べ替えないため、「チェック済みを先頭」でチェックを付け外しした行は動かない)
            foreach (ImageFileEntry entry in renamedEntries)
            {
                if (entries.Remove(entry))
                {
                    InsertSorted(entries, entry);
                }
            }

            return renamedEntries.Count > 0;
        }


        /// <summary>
        /// 一覧の反映後に、表示中の画像・番号・ファイル名一覧の選択を合わせる
        /// 表示中の画像が残っていればその表示を続け、消えた場合は次の画像 (最後なら前の画像) を表示する
        /// </summary>
        /// <param name="entries">画像の一覧</param>
        /// <param name="current">表示中の画像 (消えた・未選択の場合は null)</param>
        /// <param name="isCurrentRenamed">表示中の画像がリネームされたか</param>
        /// <param name="nextIndex">表示中の画像が消えたときに、次に表示する画像の位置 (消えていなければ -1)</param>
        /// <param name="hadEntries">反映前に画像が1件以上あったか</param>
        private void ShowAfterFolderChanges(
            ObservableCollection<ImageFileEntry> entries,
            ImageFileEntry? current,
            bool isCurrentRenamed,
            int nextIndex,
            bool hadEntries
        )
        {
            if (current is not null)
            {
                _currentIndex = entries.IndexOf(current);
                UpdatePosition();
                if (!isCurrentRenamed)
                {
                    return;
                }

                // 表示中の画像の名前が変わった場合は、表示を続けたままパスとファイル名の表示を更新する
                // (読み込みに失敗していた場合は、新しい名前で読み込み直す)
                ImagePath = current.Path;
                if (IsImageError)
                {
                    _ = SelectFileAtAsync(_currentIndex);
                }
                else
                {
                    MetaDataProperties.MetaFileName = current.Name;
                }

                return;
            }

            // 画像が無くなった場合は、表示をクリアして空のフォルダーのエラーを表示する
            if (entries.Count == 0)
            {
                ClearSelection();
                if (hadEntries)
                {
                    _ = ShowFolderEmptiedAsync();
                }

                return;
            }

            // 表示中の画像が消えた場合は次の画像を、一覧が空だった場合は先頭の画像を表示する
            int index = nextIndex == NoSelectionIndex ? 0 : Math.Min(nextIndex, entries.Count - 1);
            _currentIndex = NoSelectionIndex;
            _ = SelectFileAtAsync(index);
        }


        /// <summary>
        /// 一覧を並べ替えて、並び順の変わった画像を正しい位置へ移動する (同じ項目のまま移動する)
        /// </summary>
        /// <param name="entries">画像の一覧</param>
        /// <param name="comparison">並び順の比較方法</param>
        private static void SortEntries(
            ObservableCollection<ImageFileEntry> entries,
            Comparison<ImageFileEntry> comparison
        )
        {
            List<ImageFileEntry> sorted = [.. entries];
            sorted.Sort(comparison);
            for (int i = 0; i < sorted.Count; i++)
            {
                if (entries[i] != sorted[i])
                {
                    entries.Move(entries.IndexOf(sorted[i]), i);
                }
            }
        }


        /// <summary>
        /// 画像を、現在の並び順の正しい位置に入れる
        /// </summary>
        /// <param name="entries">現在の並び順に並んだ画像の一覧</param>
        /// <param name="entry">入れる画像</param>
        /// <returns>入れた位置</returns>
        private int InsertSorted(ObservableCollection<ImageFileEntry> entries, ImageFileEntry entry)
        {
            int low = 0;
            int high = entries.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (CompareEntries(entries[middle], entry) <= 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            entries.Insert(low, entry);
            return low;
        }


        /// <summary>
        /// パスのファイルが、一覧に含めるべき画像として存在するかを返す
        /// (対象の拡張子で、隠しファイル・システムファイルではなく、実際にある)
        /// </summary>
        /// <param name="path">確認するファイルのパス</param>
        /// <returns>一覧に含めるべき画像であれば true</returns>
        private static bool IsTargetFile(string path)
        {
            if (!ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                FileInfo info = new(path);
                return info.Exists && (info.Attributes & SkippedFileAttributes) == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }


        /// <summary>
        /// 指定したパスの画像を、Delete で delete フォルダーへ移動している最中かを返す
        /// (移動中の画像は、一覧からの削除を移動の処理に任せる)
        /// </summary>
        /// <param name="path">確認するファイルのパス</param>
        /// <returns>移動中であれば true</returns>
        private bool IsDeletingByUser(string path)
        {
            return _isDeleting && _deletingPaths.Contains(path);
        }


        /// <summary>
        /// 開いているフォルダーの画像が外部ですべて無くなったときに、空のフォルダーのエラーを表示する
        /// </summary>
        private async Task ShowFolderEmptiedAsync()
        {
            string folderPath = _currentFolder?.Path ?? string.Empty;
            try
            {
                await ShowDialogAsync(OpenFolderTitle, $"{NoImageFilesText}\n{folderPath}", null);
            }
            catch (Exception)
            {
                // 別のダイアログを表示中の場合は表示できないため、表示のクリアだけにする
            }
        }
        #endregion フォルダー監視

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


        /// <summary>
        /// 「表示」メニューの「等倍 (100%)」、Ctrl+1 のコマンド
        /// 画像の1ピクセルを画面の1ピクセルで表示する (ピントの確認用)
        /// </summary>
        [RelayCommand]
        private void ZoomActualSize() => ZoomRequested?.Invoke(ZoomAction.ActualSize);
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
        /// 表示中の画像の番号 (1 始まり。未選択時は空)
        /// </summary>
        [ObservableProperty]
        public partial string CurrentNumberText { get; set; } = string.Empty;

        /// <summary>
        /// 開いているフォルダーの画像の件数
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasFiles))]
        [NotifyCanExecuteChangedFor(nameof(ExportMetadataCsvCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        [NotifyCanExecuteChangedFor(nameof(ShowInExplorerCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenWithDefaultAppCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenWithAppPickerCommand))]
        [NotifyCanExecuteChangedFor(nameof(CopyImageCommand))]
        [NotifyCanExecuteChangedFor(nameof(CopyImagePathCommand))]
        [NotifyCanExecuteChangedFor(nameof(CopyImageNameCommand))]
        [NotifyCanExecuteChangedFor(nameof(ToggleCheckCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeleteWithConfirmCommand))]
        [NotifyCanExecuteChangedFor(nameof(CheckAllCommand))]
        [NotifyCanExecuteChangedFor(nameof(InvertChecksCommand))]
        public partial int TotalCount { get; set; } = 0;

        /// <summary>
        /// 画像が1件以上あるか (フッターの番号入力欄は、画像がある場合だけ使える)
        /// </summary>
        public bool HasFiles => TotalCount > 0;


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

        #region 右クリックメニュー
        // ファイル名一覧の右クリックメニューの、表示中の画像への操作
        // (右クリックした行の画像に切り替えてからメニューを開くため、表示中の画像が対象になる)

        /// <summary>
        /// 右クリックメニューの「エクスプローラーで表示」のコマンド
        /// 表示中の画像を選んだ状態で、開いているフォルダーをエクスプローラーで開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task ShowInExplorerAsync()
        {
            ImageFileEntry? entry = GetCurrentEntry();
            if (entry is null || _currentFolder is null)
            {
                return;
            }

            // ファイルが移動・削除されていると表示できないため、失敗した場合はダイアログで知らせる
            bool isLaunched;
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(entry.Path);
                FolderLauncherOptions options = new();
                options.ItemsToSelect.Add(file);
                isLaunched = await Launcher.LaunchFolderAsync(_currentFolder, options);
            }
            catch (Exception)
            {
                isLaunched = false;
            }

            if (!isLaunched)
            {
                await ShowDialogAsync(ShowInExplorerTitle, ShowInExplorerFailedText, null);
            }
        }


        /// <summary>
        /// 右クリックメニューの「既定のアプリで開く」のコマンド
        /// 表示中の画像を、Windows で関連付けられたアプリで開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task OpenWithDefaultAppAsync()
        {
            ImageFileEntry? entry = GetCurrentEntry();
            if (entry is null)
            {
                return;
            }

            bool isLaunched;
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(entry.Path);
                isLaunched = await Launcher.LaunchFileAsync(file);
            }
            catch (Exception)
            {
                isLaunched = false;
            }

            if (!isLaunched)
            {
                await ShowDialogAsync(OpenWithDefaultAppTitle, OpenWithDefaultAppFailedText, null);
            }
        }


        /// <summary>
        /// 右クリックメニューの「プログラムから開く」のコマンド
        /// Windows のアプリの選択画面を表示し、選んだアプリで表示中の画像を開く
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task OpenWithAppPickerAsync()
        {
            ImageFileEntry? entry = GetCurrentEntry();
            if (entry is null)
            {
                return;
            }

            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(entry.Path);
                LauncherOptions options = new() { DisplayApplicationPicker = true };

                // WinUI 3 ではアプリの選択画面を表示するウィンドウを指定する必要がある
                WinRT.Interop.InitializeWithWindow.Initialize(options, App.WindowHandle);

                // アプリの選択画面で「キャンセル」した場合も false が返るため、結果では知らせない
                await Launcher.LaunchFileAsync(file, options);
            }
            catch (Exception)
            {
                // ファイルが移動・削除されているなどで開けなかった場合は知らせる
                await ShowDialogAsync(OpenWithAppPickerTitle, OpenWithDefaultAppFailedText, null);
            }
        }


        /// <summary>
        /// 右クリックメニュー・フッターの「画像をコピー」のコマンド
        /// 2枚以上チェックしている場合は、チェックした画像を一覧の順にファイルとしてまとめてコピーする
        /// (エクスプローラーでは全部のファイルが貼り付けられる。画像としては入れないため、ペイントなどへは貼り付けられない)
        /// それ以外の場合は、表示中の画像をファイルと画像の両方の形式でコピーする
        /// (エクスプローラーではファイルとして、ペイントなど画像を扱うアプリでは画像として貼り付けられる)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task CopyImageAsync()
        {
            List<ImageFileEntry> targets = GetCopyTargets();
            if (targets.Count == 0)
            {
                return;
            }

            try
            {
                // インターフェース型へのコレクション式は CsWinRT の警告になるため、具体的な型に入れて渡す
                List<IStorageItem> items = [];
                foreach (ImageFileEntry entry in targets)
                {
                    items.Add(await StorageFile.GetFileFromPathAsync(entry.Path));
                }

                DataPackage package = new();
                package.SetStorageItems(items);

                // クリップボードに画像として入れられるのは1枚だけのため、1枚をコピーするときだけ画像としても入れる
                // (画像のデータは、貼り付けられたときに読み込む。大きな画像でもすぐにコピーを終える)
                if (items.Count == 1 && items[0] is StorageFile file)
                {
                    package.SetBitmap(RandomAccessStreamReference.CreateFromFile(file));
                }

                Clipboard.SetContent(package);
            }
            catch (Exception)
            {
                // ファイルが移動・削除されている、ほかのアプリがクリップボードを使っているなどでコピーできなかった
                await ShowDialogAsync(CopyTitle, CopyImageFailedText, null);
            }
        }


        /// <summary>
        /// コピーする画像を集める
        /// 2枚以上チェックしている場合はチェックした画像 (一覧の順)、それ以外の場合は表示中の画像
        /// </summary>
        /// <returns>コピーする画像 (表示中の画像が無い場合は空)</returns>
        private List<ImageFileEntry> GetCopyTargets()
        {
            List<ImageFileEntry> targets = [];
            if (CheckedCount >= MultipleCheckCount)
            {
                foreach (ImageFileEntry entry in FileEntries)
                {
                    if (entry.IsChecked)
                    {
                        targets.Add(entry);
                    }
                }

                return targets;
            }

            ImageFileEntry? current = GetCurrentEntry();
            if (current is not null)
            {
                targets.Add(current);
            }

            return targets;
        }


        /// <summary>
        /// 右クリックメニューの「パスをコピー」のコマンド (表示中の画像のフルパスをクリップボードにコピーする)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task CopyImagePathAsync()
        {
            ImageFileEntry? entry = GetCurrentEntry();
            if (entry is not null)
            {
                await CopyTextAsync(entry.Path);
            }
        }


        /// <summary>
        /// 右クリックメニューの「ファイル名をコピー」のコマンド (表示中の画像のファイル名をクリップボードにコピーする)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task CopyImageNameAsync()
        {
            ImageFileEntry? entry = GetCurrentEntry();
            if (entry is not null)
            {
                await CopyTextAsync(entry.Name);
            }
        }


        /// <summary>
        /// 右クリックメニューの「チェック」のコマンド (表示中の画像のチェックを切り替える。Space と同じ)
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private void ToggleCheck() => ToggleCurrentCheck();


        /// <summary>
        /// 右クリックメニューの「削除」のコマンド
        /// 右クリックは押し間違えやすいため、Delete キーと違い、確認してから delete フォルダーへ移動する
        /// </summary>
        [RelayCommand(CanExecute = nameof(HasFiles))]
        private async Task DeleteWithConfirmAsync()
        {
            ImageFileEntry? target = GetCurrentEntry();
            StorageFolder? folder = _currentFolder;
            if (target is null || folder is null || _isDeleting || _isUndoing)
            {
                return;
            }

            // 誤操作を防ぐため、ファイル名と移動先を確認する (既定のボタンはキャンセル)
            string confirm = string.Format(
                DeleteConfirmFormat,
                target.Name,
                Path.Combine(folder.Path, DeleteFolderName)
            );
            if (!await ShowDialogAsync(DeleteImageTitle, confirm, DeleteConfirmButtonLabel))
            {
                return;
            }

            // 確認中に、フォルダーの監視などで表示中の画像が変わった場合は、確認した画像と違うため移動しない
            if (!IsCurrentEntry(target))
            {
                return;
            }

            await DeleteSelectedAsync();
        }


        /// <summary>
        /// 表示中の画像を返す
        /// </summary>
        /// <returns>表示中の画像 (未選択の場合は null)</returns>
        private ImageFileEntry? GetCurrentEntry()
        {
            if (_currentIndex < 0 || _currentIndex >= FileEntries.Count)
            {
                return null;
            }

            return FileEntries[_currentIndex];
        }


        /// <summary>
        /// 文字列をクリップボードにコピーする
        /// (ほかのアプリがクリップボードを使っている間はコピーできないことがあるため、失敗したら知らせる)
        /// </summary>
        /// <param name="text">コピーする文字列</param>
        private static async Task CopyTextAsync(string text)
        {
            try
            {
                DataPackage package = new();
                package.SetText(text);
                Clipboard.SetContent(package);
            }
            catch (Exception)
            {
                await ShowDialogAsync(CopyTitle, CopyFailedText, null);
            }
        }
        #endregion 右クリックメニュー
    }
}
