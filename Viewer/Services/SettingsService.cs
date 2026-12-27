/// <summary>
/// - SettingsService.cs
/// - 設定の保存・読み込みを行うサービス
/// </summary>

using System.Globalization;
using Windows.Storage;

using Viewer.Enums;

using static Viewer.Constants.RenameConstants;
using static Viewer.Constants.SettingsConstants;


namespace Viewer.Services
{
    /// <summary>
    /// 設定の保存・読み込みを行うサービス
    /// 設定はアプリの設定 (ApplicationData.LocalSettings) に保存する (テーマの保存方式と同じ)
    /// アプリの設定を使えない環境では、保存せずに、起動している間だけ値を持つ
    /// </summary>
    public class SettingsService : ISettingsService
    {
        /// <summary>
        /// 読み込んだ・設定した値 (アプリの設定を使えない環境でも、起動している間は値を保つ)
        /// </summary>
        private readonly Dictionary<string, string> _values = [];

        /// <summary>
        /// 既定の JPG フォルダー (ピクチャー\Viewer\JPG)
        /// </summary>
        public string DefaultJpgFolder { get; }

        /// <summary>
        /// 既定の RAW フォルダー (ピクチャー\Viewer\RAW)
        /// </summary>
        public string DefaultRawFolder { get; }

        /// <summary>
        /// 既定の振り分けのフォルダー (ピクチャー\Viewer)
        /// </summary>
        public string DefaultDistributeFolder { get; }

        /// <summary>
        /// 起動時にメインウィンドウで開く JPG フォルダー
        /// </summary>
        public string JpgFolder
        {
            get => GetValue(JpgFolderSettingKey, DefaultJpgFolder);
            set => SetValue(JpgFolderSettingKey, value);
        }

        /// <summary>
        /// 比較・リネームで RAW フォルダーの初期値にするフォルダー
        /// </summary>
        public string RawFolder
        {
            get => GetValue(RawFolderSettingKey, DefaultRawFolder);
            set => SetValue(RawFolderSettingKey, value);
        }

        /// <summary>
        /// 振り分けで、フォルダーの初期値にするフォルダー
        /// </summary>
        public string DistributeFolder
        {
            get => GetValue(DistributeFolderSettingKey, DefaultDistributeFolder);
            set => SetValue(DistributeFolderSettingKey, value);
        }

        /// <summary>
        /// ファイル名の一括変更の「検索する文字列」の既定値
        /// </summary>
        public string RenameFindText
        {
            get => GetValue(RenameFindTextSettingKey, string.Empty);
            set => SetValue(RenameFindTextSettingKey, value);
        }

        /// <summary>
        /// ファイル名の一括変更の「任意の文字列」の既定値
        /// </summary>
        public string RenamePrefix
        {
            get => GetValue(RenamePrefixSettingKey, string.Empty);
            set => SetValue(RenamePrefixSettingKey, value);
        }

        /// <summary>
        /// ファイル名の一括変更の「桁数」(連番) の既定値 (保存値が数値でない場合は既定値。範囲外は範囲内に収める)
        /// </summary>
        public int RenameDigits
        {
            get => int.TryParse(GetValue(RenameDigitsSettingKey, string.Empty), out int digits)
                ? Math.Clamp(digits, MinDigits, MaxDigits)
                : DefaultDigits;
            set => SetValue(
                RenameDigitsSettingKey,
                Math.Clamp(value, MinDigits, MaxDigits).ToString(CultureInfo.InvariantCulture)
            );
        }

        /// <summary>
        /// ファイル名一覧を表示するか (前回の表示状態。未設定・読み込めない場合は表示)
        /// </summary>
        public bool IsFileListVisible
        {
            get => GetBool(FileListVisibleSettingKey, true);
            set => SetValue(FileListVisibleSettingKey, value.ToString());
        }

        /// <summary>
        /// メタデータを表示するか (前回の表示状態。未設定・読み込めない場合は表示)
        /// </summary>
        public bool IsMetadataVisible
        {
            get => GetBool(MetadataVisibleSettingKey, true);
            set => SetValue(MetadataVisibleSettingKey, value.ToString());
        }

        /// <summary>
        /// ファイル名一覧の並び順 (前回の並び順。未設定・読み込めない場合は「ファイル名 (昇順)」)
        /// </summary>
        public FileSortMode SortMode
        {
            get => Enum.TryParse(GetValue(SortModeSettingKey, string.Empty), out FileSortMode mode)
                && Enum.IsDefined(mode)
                ? mode
                : FileSortMode.NameAscending;
            set => SetValue(SortModeSettingKey, value.ToString());
        }

        /// <summary>
        /// 最近開いたフォルダー (新しい順。最大 5 件。未設定・読み込めない場合は空)
        /// </summary>
        public List<string> RecentFolders
        {
            get
            {
                List<string> folders = [];
                string saved = GetValue(RecentFoldersSettingKey, string.Empty);
                foreach (string path in saved.Split(RecentFolderSeparator, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (folders.Count < MaxRecentFolders)
                    {
                        folders.Add(path);
                    }
                }

                return folders;
            }
            set => SetValue(RecentFoldersSettingKey, string.Join(RecentFolderSeparator, value));
        }


        /// <summary>
        /// コンストラクタ
        /// 既定のフォルダーは、ピクチャーフォルダーの中の Viewer フォルダーにする
        /// (ピクチャーフォルダーが OneDrive などへ移動されている PC でも、実際のピクチャーフォルダーを使う)
        /// </summary>
        public SettingsService()
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(pictures))
            {
                pictures = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    FallbackPicturesFolderName
                );
            }

            DefaultDistributeFolder = Path.Combine(pictures, AppFolderName);
            DefaultJpgFolder = Path.Combine(DefaultDistributeFolder, DefaultJpgSubFolderName);
            DefaultRawFolder = Path.Combine(DefaultDistributeFolder, DefaultRawSubFolderName);
        }


        /// <summary>
        /// 設定が既定のフォルダーのままのものについて、フォルダーが無ければ作成する
        /// 作成できなかった場合 (権限がない・同期が終わっていないなど) は、何もせずに続ける
        /// </summary>
        public void EnsureDefaultFolders()
        {
            EnsureFolder(JpgFolder, DefaultJpgFolder);
            EnsureFolder(RawFolder, DefaultRawFolder);
            EnsureFolder(DistributeFolder, DefaultDistributeFolder);
        }


        /// <summary>
        /// 設定のフォルダーが既定のフォルダーのままで、存在しなければ作成する
        /// </summary>
        /// <param name="current">設定されているフォルダー</param>
        /// <param name="defaultFolder">既定のフォルダー</param>
        private static void EnsureFolder(string current, string defaultFolder)
        {
            if (!string.Equals(current, defaultFolder, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(defaultFolder);
            }
            catch (Exception)
            {
                // 作れない場合は、そのフォルダーを開かずに起動する
            }
        }


        /// <summary>
        /// 保存したサブウィンドウの大きさを取得する (表示倍率 100% のときのピクセル数)
        /// 保存されていない・読み込めない・小さすぎる場合は、既定の大きさを返す
        /// </summary>
        /// <param name="windowName">ウィンドウの名前</param>
        /// <param name="defaultWidth">保存されていない場合の幅</param>
        /// <param name="defaultHeight">保存されていない場合の高さ</param>
        /// <returns>ウィンドウの幅と高さ</returns>
        public (int Width, int Height) GetWindowSize(string windowName, int defaultWidth, int defaultHeight)
        {
            string key = string.Format(WindowSizeSettingKeyFormat, windowName);
            string[] parts = GetValue(key, string.Empty).Split(WindowSizeSeparator);
            if (parts.Length == 2
                && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
                && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int height)
                && width >= MinSavedWindowSize
                && height >= MinSavedWindowSize)
            {
                return (width, height);
            }

            return (defaultWidth, defaultHeight);
        }


        /// <summary>
        /// サブウィンドウの大きさを保存する (表示倍率 100% のときのピクセル数)
        /// </summary>
        /// <param name="windowName">ウィンドウの名前</param>
        /// <param name="width">ウィンドウの幅</param>
        /// <param name="height">ウィンドウの高さ</param>
        public void SetWindowSize(string windowName, int width, int height)
        {
            string key = string.Format(WindowSizeSettingKeyFormat, windowName);
            string value = string.Concat(
                width.ToString(CultureInfo.InvariantCulture),
                WindowSizeSeparator.ToString(),
                height.ToString(CultureInfo.InvariantCulture)
            );
            SetValue(key, value);
        }


        /// <summary>
        /// true / false の設定の値を取得する (保存されていない・読み込めない場合は既定値)
        /// </summary>
        /// <param name="key">設定のキー</param>
        /// <param name="defaultValue">既定値</param>
        /// <returns>設定の値</returns>
        private bool GetBool(string key, bool defaultValue)
        {
            return bool.TryParse(GetValue(key, string.Empty), out bool value) ? value : defaultValue;
        }


        /// <summary>
        /// 設定の値を取得する (保存されていない・読み込めない場合は既定値)
        /// </summary>
        /// <param name="key">設定のキー</param>
        /// <param name="defaultValue">既定値</param>
        /// <returns>設定の値</returns>
        private string GetValue(string key, string defaultValue)
        {
            if (_values.TryGetValue(key, out string? cached))
            {
                return cached;
            }

            string value = defaultValue;
            try
            {
                if (ApplicationData.Current.LocalSettings.Values[key] is string saved)
                {
                    value = saved;
                }
            }
            catch (Exception)
            {
                // パッケージ外での実行などでアプリの設定を使えない場合は、既定値で動作する
            }

            _values[key] = value;
            return value;
        }


        /// <summary>
        /// 設定の値を変更して、すぐに保存する
        /// 保存できなかった場合も、起動している間は変更後の値を使う
        /// </summary>
        /// <param name="key">設定のキー</param>
        /// <param name="value">新しい値</param>
        private void SetValue(string key, string value)
        {
            _values[key] = value;
            try
            {
                ApplicationData.Current.LocalSettings.Values[key] = value;
            }
            catch (Exception)
            {
                // 保存できなくても、起動している間は変更後の値で動作する
            }
        }
    }
}
