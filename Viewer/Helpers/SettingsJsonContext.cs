/// <summary>
/// - SettingsJsonContext.cs
/// - 設定の JSON の変換をソース生成で行うためのコンテキスト
/// </summary>

using System.Text.Json.Serialization;

using Viewer.Models;


namespace Viewer.Helpers
{
    /// <summary>
    /// 設定の JSON の変換をソース生成で行うためのコンテキスト
    /// インデントを付けて書き、テーマは数値ではなく名前 ("Dark" など) で書く
    /// </summary>
    [JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
    [JsonSerializable(typeof(SettingsData))]
    internal partial class SettingsJsonContext : JsonSerializerContext
    {
    }
}
