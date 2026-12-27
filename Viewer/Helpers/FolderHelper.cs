/// <summary>
/// - FolderHelper.cs
/// - パスからフォルダーを取得する
/// </summary>

using Windows.Storage;


namespace Viewer.Helpers
{
    /// <summary>
    /// パスからフォルダーを取得する
    /// (設定のフォルダーを、各ウィンドウの初期値・「設定値に戻す」で使うときに共通に使う)
    /// </summary>
    public static class FolderHelper
    {
        /// <summary>
        /// パスのフォルダーを取得する
        /// </summary>
        /// <param name="path">フォルダーのパス</param>
        /// <returns>フォルダー (空・存在しない・開けない場合は null)</returns>
        public static async Task<StorageFolder?> GetFolderOrNullAsync(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                {
                    return null;
                }

                return await StorageFolder.GetFolderFromPathAsync(path);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
