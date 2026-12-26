/// <summary>
/// - DistributeKind.cs
/// - 振り分けの対象のファイルの種類
/// </summary>


namespace Viewer.Enums
{
    /// <summary>
    /// 振り分けの対象のファイルの種類
    /// </summary>
    public enum DistributeKind
    {
        /// <summary>
        /// RAW データ (対象の拡張子は FileConstants.RawExtensions)
        /// </summary>
        Raw,

        /// <summary>
        /// JPG (.jpg / .jpeg)
        /// </summary>
        Jpg,
    }
}
