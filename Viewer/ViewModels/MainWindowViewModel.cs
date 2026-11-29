/// <summary>
/// - MainWindowViewModel.cs
/// - MainWindowのViewModel
/// </summary>

using System.Collections.ObjectModel;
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
        /// 画像ファイルの一覧を取得するごとに増やす番号 (古い取得の結果で、新しい一覧を上書きしないために使う)
        /// </summary>
        private int _loadVersion = 0;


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

            // 画像ファイルの一覧を取得する (取得中はフッターのフォルダーアイコンをグレーにする)
            int version = ++_loadVersion;
            bool wasLoaded = IsFolderLoaded;
            IsFolderLoaded = false;
            List<ImageFileEntry>? entries = await GetImageEntriesAsync(folder);

            // 取得中に別のフォルダーを開いた場合は、新しい方の結果を残す
            if (version != _loadVersion)
            {
                return;
            }

            // 一覧を取得できない・画像が1件もない場合は、エラーを表示して現在開いているフォルダーのままにする
            if (entries is null || entries.Count == 0)
            {
                IsFolderLoaded = wasLoaded;
                string message = entries is null ? OpenFolderFailedText : $"{NoImageFilesText}\n{folder.Path}";
                await ShowDialogAsync(OpenFolderTitle, message, null);
                return;
            }

            // 比較ウィンドウ・Delete・エクスプローラーで開く機能で参照できるよう、開いたフォルダーを保持する
            _currentFolder = folder;
            OpenFolderInExplorerCommand.NotifyCanExecuteChanged();
            FolderPath = folder.Path;
            await ShowEntriesAsync(entries);
        }


        /// <summary>
        /// フォルダー直下の画像ファイルの一覧を、ファイル名順 (大文字小文字は区別しない) で取得する
        /// 画像そのものは読み込まず、パスだけを集めるため、ファイル数が多くてもすぐに一覧がそろう
        /// </summary>
        /// <param name="folder">対象のフォルダー</param>
        /// <returns>画像ファイルの一覧 (フォルダーを読み込めない場合は null)</returns>
        private static async Task<List<ImageFileEntry>?> GetImageEntriesAsync(StorageFolder folder)
        {
            string folderPath = folder.Path;
            try
            {
                // ファイル数が多い場合に画面が止まらないよう、別スレッドで列挙する
                return await Task.Run(() => EnumerateImageEntries(folderPath));
            }
            catch (Exception)
            {
                return null;
            }
        }


        /// <summary>
        /// フォルダー直下の画像ファイルを列挙して、ファイル名順に並べる
        /// 隠しファイル・システムファイルと、アクセスできないファイルは対象にしない (EnumerationOptions の既定)
        /// </summary>
        /// <param name="folderPath">対象のフォルダーのパス</param>
        /// <returns>画像ファイルの一覧</returns>
        private static List<ImageFileEntry> EnumerateImageEntries(string folderPath)
        {
            HashSet<string> extensions = new(ImageExtensions, StringComparer.OrdinalIgnoreCase);
            List<ImageFileEntry> entries = [];
            foreach (string path in Directory.EnumerateFiles(folderPath, AllFilesPattern, new EnumerationOptions()))
            {
                if (extensions.Contains(Path.GetExtension(path)))
                {
                    entries.Add(new ImageFileEntry(path));
                }
            }

            entries.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase));
            return entries;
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
            List<ImageFileEntry>? entries = await GetImageEntriesAsync(_currentFolder);
            if (version != _loadVersion)
            {
                return;
            }

            await ShowEntriesAsync(entries ?? []);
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
        /// ヘッダーメニューの「ファイル名の一括変更」が押されたとき (Ctrl+R) のコマンド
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
        #endregion ファイル名一覧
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
                await LoadMetadataAsync(file);
            }
            catch (Exception)
            {
                ClearMetadata();
                MetaDataProperties.MetaFileName = file.Name;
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
            if (_currentIndex < FileEntries.Count - 1)
            {
                await SelectFileAtAsync(_currentIndex + 1);
            }
        }


        /// <summary>
        /// 先頭の画像に移動する（Home キー）
        /// </summary>
        public async void SelectFirst()
        {
            if (FileEntries.Count > 0 && _currentIndex != 0)
            {
                await SelectFileAtAsync(0);
            }
        }


        /// <summary>
        /// 最後の画像に移動する（End キー）
        /// </summary>
        public async void SelectLast()
        {
            int lastIndex = FileEntries.Count - 1;
            if (lastIndex >= 0 && _currentIndex != lastIndex)
            {
                await SelectFileAtAsync(lastIndex);
            }
        }


        /// <summary>
        /// 入力された番号 (1 始まり) の画像に移動する（フッターの番号入力欄）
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
        /// （Deleteキー / メニュー）
        /// ゴミ箱には送らず、delete フォルダーに残るため、後から元に戻せる
        /// </summary>
        public async Task DeleteSelectedAsync()
        {
            // 移動中に再度呼ばれた場合は、同じ画像を二重に処理しないよう受け付けない
            if (_isDeleting)
            {
                return;
            }

            // フォルダーを開いていない場合や、画像が選択されていない場合は何もしない
            if (_currentFolder is null || _currentIndex < 0 || _currentIndex >= FileEntries.Count)
            {
                return;
            }

            ObservableCollection<ImageFileEntry> entries = FileEntries;
            ImageFileEntry target = entries[_currentIndex];

            // 開いているフォルダー内の delete フォルダー (既にあればそのまま使う) へ移動する
            // 同名ファイルが既にある場合は、連番を付けて移動する (上書きしない)
            _isDeleting = true;
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(target.Path);
                StorageFolder deleteFolder = await _currentFolder.CreateFolderAsync(
                    DeleteFolderName, CreationCollisionOption.OpenIfExists
                );
                await file.MoveAsync(deleteFolder, file.Name, NameCollisionOption.GenerateUniqueName);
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
            }

            // 移動中に別のフォルダーを開いていた場合は、新しい一覧を変えない
            int removedIndex = entries.IndexOf(target);
            if (entries != FileEntries || removedIndex < 0)
            {
                return;
            }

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
        /// 表示中の画像の番号 (1 始まり。未選択時は空)
        /// </summary>
        [ObservableProperty]
        public partial string CurrentNumberText { get; set; } = string.Empty;

        /// <summary>
        /// 開いているフォルダーの画像の件数
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasFiles))]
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
    }
}
