/// <summary>
/// - SettingsJsonHelper.cs
/// - 設定を JSON の文字列に変換する・JSON の文字列から読み込む
/// </summary>

using System.Text.Encodings.Web;
using System.Text.Json;

using Viewer.Models;


namespace Viewer.Helpers
{
    /// <summary>
    /// 設定を JSON の文字列に変換する・JSON の文字列から読み込む
    /// リリースビルドではトリミングするため、リフレクションを使わないソース生成の変換を使う
    /// </summary>
    public static class SettingsJsonHelper
    {
        /// <summary>
        /// 変換に使う設定 (日本語の文字列を \uXXXX にせず、そのまま読める形で書く)
        /// </summary>
        private static readonly SettingsJsonContext Context = new(
            new JsonSerializerOptions(SettingsJsonContext.Default.Options)
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }
        );


        /// <summary>
        /// 設定を JSON の文字列に変換する
        /// </summary>
        /// <param name="data">設定の内容</param>
        /// <returns>JSON の文字列</returns>
        public static string Serialize(SettingsData data)
        {
            return JsonSerializer.Serialize(data, Context.SettingsData);
        }


        /// <summary>
        /// JSON の文字列から設定を読み込む
        /// </summary>
        /// <param name="json">JSON の文字列</param>
        /// <returns>設定の内容 (JSON の形式が正しくない場合は null)</returns>
        public static SettingsData? Deserialize(string json)
        {
            try
            {
                return JsonSerializer.Deserialize(json, Context.SettingsData);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
