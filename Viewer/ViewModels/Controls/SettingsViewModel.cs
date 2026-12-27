/// <summary>
/// - SettingsViewModel.cs
/// - SettingsControlのViewModel
/// </summary>

using Windows.Storage;
using Windows.Storage.Pickers;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Viewer.Enums;

using Viewer.Helpers;

using Viewer.Models;

using Viewer.Services;

using static Viewer.Constants.FileConstants;
using static Viewer.Constants.RenameConstants;
using static Viewer.Constants.SettingsConstants;


namespace Viewer.ViewModels.Controls
{
    /// <summary>
    /// 設定画面 (SettingsControl) のViewModel
    /// 設定を変えると、すぐに反映して保存する (保存ボタンは無い)
    /// </summary>
    public partial class SettingsViewModel : ObservableObject, IDisposable
    {
        /// <summary>
        /// 設定の保存・読み込みを行うサービス
        /// </summary>
        private readonly ISettingsService _settingsService;

        /// <summary>
        /// テーマの切り替えを行うサービス
        /// </summary>
        private readonly IThemeService _themeService;

        /// <summary>
        /// 設定を画面に読み込んでいる最中か (読み込みによる変更を、保存し直さないために使う)
        /// </summary>
        private bool _isLoading = false;

        /// <summary>
        /// フォルダー選択ダイアログの表示に使うウィンドウハンドル (貼り付け先の SubWindow から設定される)
        /// </summary>
        public nint WindowHandle { get; set; }


        /// <summary>
        /// コンストラクタ
        /// 現在の設定を読み込み、表示メニューでテーマが切り替わったときに追従できるようにする
        /// </summary>
        /// <param name="settingsService">設定の保存・読み込みを行うサービス</param>
        /// <param name="themeService">テーマの切り替えを行うサービス</param>
        public SettingsViewModel(ISettingsService settingsService, IThemeService themeService)
        {
            _settingsService = settingsService;
            _themeService = themeService;

            _isLoading = true;
            ThemeIndex = (int)_themeService.Theme;
            JpgFolder = _settingsService.JpgFolder;
            RawFolder = _settingsService.RawFolder;
            DistributeFolder = _settingsService.DistributeFolder;
            RenameFindText = _settingsService.RenameFindText;
            RenamePrefix = _settingsService.RenamePrefix;
            RenameDigits = _settingsService.RenameDigits;
            _isLoading = false;

            _themeService.ThemeChanged += OnThemeChanged;
        }


        /// <summary>
        /// 設定画面を閉じるときに、テーマの変更の受け取りをやめる
        /// </summary>
        public void Dispose()
        {
            _themeService.ThemeChanged -= OnThemeChanged;
        }


        #region 表示
        /// <summary>
        /// テーマの選択 (0: Windows の設定に合わせる、1: ライト、2: ダーク。AppTheme の値と同じ)
        /// </summary>
        [ObservableProperty]
        public partial int ThemeIndex { get; set; }


        /// <summary>
        /// テーマの選択が変わったときに、テーマを切り替える (表示メニューのチェックも、切り替えの通知で合う)
        /// </summary>
        /// <param name="value">選んだテーマの値</param>
        partial void OnThemeIndexChanged(int value)
        {
            if (_isLoading || !Enum.IsDefined(typeof(AppTheme), value))
            {
                return;
            }

            _themeService.SetTheme((AppTheme)value);
        }


        /// <summary>
        /// テーマが切り替わったときに、設定画面の選択を合わせる (表示メニュー・Ctrl+Shift+T での切り替えに追従する)
        /// </summary>
        /// <param name="theme">切り替わった後のテーマ</param>
        private void OnThemeChanged(AppTheme theme)
        {
            _isLoading = true;
            ThemeIndex = (int)theme;
            _isLoading = false;
        }
        #endregion 表示

        #region 起動・復元
        /// <summary>
        /// 起動時にメインウィンドウで開く JPG フォルダー (比較・リネームでも JPG フォルダーの初期値にする)
        /// </summary>
        [ObservableProperty]
        public partial string JpgFolder { get; set; } = string.Empty;

        /// <summary>
        /// 比較・リネームで RAW フォルダーの初期値にするフォルダー
        /// </summary>
        [ObservableProperty]
        public partial string RawFolder { get; set; } = string.Empty;

        /// <summary>
        /// 振り分けで、フォルダーの初期値にするフォルダー
        /// </summary>
        [ObservableProperty]
        public partial string DistributeFolder { get; set; } = string.Empty;


        /// <summary>
        /// JPG フォルダーが変わったときに、設定に保存する
        /// </summary>
        /// <param name="value">新しいフォルダーのパス</param>
        partial void OnJpgFolderChanged(string value)
        {
            if (!_isLoading)
            {
                _settingsService.JpgFolder = value;
            }
        }


        /// <summary>
        /// RAW フォルダーが変わったときに、設定に保存する
        /// </summary>
        /// <param name="value">新しいフォルダーのパス</param>
        partial void OnRawFolderChanged(string value)
        {
            if (!_isLoading)
            {
                _settingsService.RawFolder = value;
            }
        }


        /// <summary>
        /// 振り分けのフォルダーが変わったときに、設定に保存する
        /// </summary>
        /// <param name="value">新しいフォルダーのパス</param>
        partial void OnDistributeFolderChanged(string value)
        {
            if (!_isLoading)
            {
                _settingsService.DistributeFolder = value;
            }
        }


        /// <summary>
        /// 「JPG フォルダー」の「選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickJpgFolderAsync()
        {
            StorageFolder? folder = await PickFolderDialogAsync();
            if (folder is not null)
            {
                JpgFolder = folder.Path;
            }
        }


        /// <summary>
        /// 「RAW フォルダー」の「選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickRawFolderAsync()
        {
            StorageFolder? folder = await PickFolderDialogAsync();
            if (folder is not null)
            {
                RawFolder = folder.Path;
            }
        }


        /// <summary>
        /// 「振り分けのフォルダー」の「選択」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private async Task PickDistributeFolderAsync()
        {
            StorageFolder? folder = await PickFolderDialogAsync();
            if (folder is not null)
            {
                DistributeFolder = folder.Path;
            }
        }


        /// <summary>
        /// 「JPG フォルダー」の「既定に戻す」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private void ResetJpgFolder() => JpgFolder = _settingsService.DefaultJpgFolder;


        /// <summary>
        /// 「RAW フォルダー」の「既定に戻す」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private void ResetRawFolder() => RawFolder = _settingsService.DefaultRawFolder;


        /// <summary>
        /// 「振り分けのフォルダー」の「既定に戻す」が押されたときのコマンド
        /// </summary>
        [RelayCommand]
        private void ResetDistributeFolder() => DistributeFolder = _settingsService.DefaultDistributeFolder;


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
        #endregion 起動・復元

        #region 一括変更
        /// <summary>
        /// ファイル名の一括変更の「検索する文字列」の既定値
        /// </summary>
        [ObservableProperty]
        public partial string RenameFindText { get; set; } = string.Empty;

        /// <summary>
        /// ファイル名の一括変更の「任意の文字列」の既定値
        /// </summary>
        [ObservableProperty]
        public partial string RenamePrefix { get; set; } = string.Empty;

        /// <summary>
        /// ファイル名の一括変更の「桁数」(連番) の既定値 (NumberBox の値に合わせて double で持つ)
        /// </summary>
        [ObservableProperty]
        public partial double RenameDigits { get; set; } = DefaultDigits;


        /// <summary>
        /// 「検索する文字列」の既定値が変わったときに、設定に保存する
        /// </summary>
        /// <param name="value">新しい文字列</param>
        partial void OnRenameFindTextChanged(string value)
        {
            if (!_isLoading)
            {
                _settingsService.RenameFindText = value;
            }
        }


        /// <summary>
        /// 「任意の文字列」の既定値が変わったときに、設定に保存する
        /// </summary>
        /// <param name="value">新しい文字列</param>
        partial void OnRenamePrefixChanged(string value)
        {
            if (!_isLoading)
            {
                _settingsService.RenamePrefix = value;
            }
        }


        /// <summary>
        /// 「桁数」の既定値が変わったときに、設定に保存する
        /// 入力欄を空にした (数値でない) 場合は保存しない。範囲外は範囲内に収めて保存する
        /// </summary>
        /// <param name="value">新しい桁数</param>
        partial void OnRenameDigitsChanged(double value)
        {
            if (!_isLoading && !double.IsNaN(value))
            {
                _settingsService.RenameDigits = (int)Math.Round(value);
            }
        }
        #endregion 一括変更

        #region 設定ファイル
        /// <summary>
        /// 設定の書き出し・読み込みの結果の表示
        /// </summary>
        [ObservableProperty]
        public partial string FileResultText { get; set; } = string.Empty;


        /// <summary>
        /// 「JSON に書き出す」が押されたときのコマンド
        /// 現在の設定 (テーマを含む) を、選んだ JSON ファイルに保存する
        /// </summary>
        [RelayCommand]
        private async Task ExportSettingsAsync()
        {
            FileSavePicker picker = new();
            picker.FileTypeChoices.Add(SettingsFileTypeLabel, new List<string> { SettingsFileExtension });
            picker.SuggestedFileName = SettingsFileSuggestedName;
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WindowHandle);

            // キャンセルされた場合は何もしない
            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is null)
            {
                return;
            }

            SettingsData data = new()
            {
                Theme = (AppTheme)ThemeIndex,
                JpgFolder = JpgFolder,
                RawFolder = RawFolder,
                DistributeFolder = DistributeFolder,
                RenameFindText = RenameFindText,
                RenamePrefix = RenamePrefix,
                RenameDigits = _settingsService.RenameDigits,
            };

            try
            {
                await FileIO.WriteTextAsync(file, SettingsJsonHelper.Serialize(data));
                FileResultText = string.Format(SettingsExportedFormat, file.Path);
            }
            catch (Exception)
            {
                FileResultText = SettingsExportFailedText;
            }
        }


        /// <summary>
        /// 「JSON から読み込む」が押されたときのコマンド
        /// 選んだ JSON ファイルの設定を、画面と設定に反映して保存する (ファイルに無い項目は変えない)
        /// 起動時に開くフォルダーは、次に起動したときから有効になる
        /// </summary>
        [RelayCommand]
        private async Task ImportSettingsAsync()
        {
            FileOpenPicker picker = new();
            picker.FileTypeFilter.Add(SettingsFileExtension);
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WindowHandle);

            // キャンセルされた場合は何もしない
            StorageFile? file = await picker.PickSingleFileAsync();
            if (file is null)
            {
                return;
            }

            SettingsData? data;
            try
            {
                data = SettingsJsonHelper.Deserialize(await FileIO.ReadTextAsync(file));
            }
            catch (Exception)
            {
                data = null;
            }

            if (data is null)
            {
                FileResultText = SettingsImportFailedText;
                return;
            }

            ApplySettings(data);
            FileResultText = string.Format(SettingsImportedFormat, file.Path);
        }


        /// <summary>
        /// 読み込んだ設定を画面に反映する (各項目の変更時の処理で、設定に保存してテーマも切り替える)
        /// </summary>
        /// <param name="data">読み込んだ設定 (null の項目は変えない)</param>
        private void ApplySettings(SettingsData data)
        {
            if (data.Theme is AppTheme theme && Enum.IsDefined(theme))
            {
                ThemeIndex = (int)theme;
            }

            JpgFolder = data.JpgFolder ?? JpgFolder;
            RawFolder = data.RawFolder ?? RawFolder;
            DistributeFolder = data.DistributeFolder ?? DistributeFolder;
            RenameFindText = data.RenameFindText ?? RenameFindText;
            RenamePrefix = data.RenamePrefix ?? RenamePrefix;
            if (data.RenameDigits is int digits)
            {
                RenameDigits = Math.Clamp(digits, MinDigits, MaxDigits);
            }
        }
        #endregion 設定ファイル
    }
}
