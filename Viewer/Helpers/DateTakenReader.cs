/// <summary>
/// - DateTakenReader.cs
/// - 画像ファイルの撮影日時を読み込む
/// </summary>

using Windows.Storage;

using Viewer.Models;

using static Viewer.Constants.MetadataConstants;


namespace Viewer.Helpers
{
    /// <summary>
    /// 画像ファイルの撮影日時を読み込む (撮影日時順の並べ替えで使う)
    /// 画像そのものやほかのメタデータは読まず、撮影日時だけを読むため、画像が多くても早く終わる
    /// </summary>
    public static class DateTakenReader
    {
        /// <summary>
        /// まだ撮影日時を読み込んでいない画像の撮影日時を読み込む (一度に読み込む数を制限して、まとめて読み込む)
        /// </summary>
        /// <param name="entries">対象の画像 (読み込み済みのものは読み直さない)</param>
        /// <param name="progress">読み込んだ件数を知らせる先 (知らせない場合は null)</param>
        /// <param name="token">取り消しのトークン (取り消されたら、読み込み途中のまとまりを終えたところで止める)</param>
        public static async Task LoadMissingAsync(
            IReadOnlyList<ImageFileEntry> entries,
            IProgress<int>? progress = null,
            CancellationToken token = default
        )
        {
            List<ImageFileEntry> targets = [];
            foreach (ImageFileEntry entry in entries)
            {
                if (!entry.IsDateTakenLoaded)
                {
                    targets.Add(entry);
                }
            }

            for (int start = 0; start < targets.Count; start += DateTakenLoadConcurrency)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                progress?.Report(start);
                int count = Math.Min(DateTakenLoadConcurrency, targets.Count - start);
                List<Task<DateTimeOffset?>> tasks = [];
                for (int i = 0; i < count; i++)
                {
                    tasks.Add(ReadAsync(targets[start + i].Path));
                }

                DateTimeOffset?[] results = await Task.WhenAll(tasks);
                for (int i = 0; i < count; i++)
                {
                    targets[start + i].SetDateTaken(results[i]);
                }
            }
        }


        /// <summary>
        /// 画像ファイルの撮影日時を読み込む
        /// </summary>
        /// <param name="path">画像ファイルのパス</param>
        /// <returns>撮影日時 (撮影日時が無い・ファイルを読み込めない場合は null)</returns>
        private static async Task<DateTimeOffset?> ReadAsync(string path)
        {
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(path);
                IDictionary<string, object> props = await file.Properties.RetrievePropertiesAsync(
                    (string[])[DateTakenKey]
                );
                if (props.TryGetValue(DateTakenKey, out object? value) && value is DateTimeOffset dateTaken)
                {
                    return ImageMetadataReader.ToDateTaken(dateTaken);
                }
            }
            catch (Exception)
            {
                // 移動・削除された、読み込めないなどの場合は、撮影日時が無いものとして扱う
            }

            return null;
        }
    }
}
