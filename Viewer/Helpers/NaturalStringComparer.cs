/// <summary>
/// - NaturalStringComparer.cs
/// - ファイル名を自然順 (エクスプローラーと同じ並び) で比較する
/// </summary>

using System.Runtime.InteropServices;


namespace Viewer.Helpers
{
    /// <summary>
    /// ファイル名を自然順で比較する (文字列の中の数字を数の大きさで比べる。例: IMG2 は IMG10 より前)
    /// Windows のエクスプローラーと同じ比較 (StrCmpLogicalW) を使い、大文字小文字は区別しない
    /// </summary>
    public static class NaturalStringComparer
    {
        /// <summary>
        /// 2つの文字列を自然順で比較する
        /// </summary>
        /// <param name="x">比較する文字列</param>
        /// <param name="y">比較する文字列</param>
        /// <returns>x が前なら負、同じなら 0、後なら正</returns>
        public static int Compare(string x, string y)
        {
            return StrCmpLogicalW(x, y);
        }


        /// <summary>
        /// 2つの文字列を、エクスプローラーと同じ自然順で比較する (Windows の API)
        /// </summary>
        /// <param name="psz1">比較する文字列</param>
        /// <param name="psz2">比較する文字列</param>
        /// <returns>psz1 が前なら負、同じなら 0、後なら正</returns>
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string psz1, string psz2);
    }
}
