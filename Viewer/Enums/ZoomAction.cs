/// <summary>
/// - ZoomAction.cs
/// - 画像の拡大・縮小の操作の種類
/// </summary>


namespace Viewer.Enums
{
    /// <summary>
    /// 画像の拡大・縮小の操作の種類
    /// ViewModel から画像表示部 (MainPanelControl) へ、どの操作を行うかを伝えるために使う
    /// </summary>
    public enum ZoomAction
    {
        /// <summary>
        /// 拡大する
        /// </summary>
        ZoomIn,

        /// <summary>
        /// 縮小する
        /// </summary>
        ZoomOut,

        /// <summary>
        /// ウィンドウに合わせた大きさに戻す
        /// </summary>
        Reset,

        /// <summary>
        /// 等倍 (画像の1ピクセルを画面の1ピクセルで表示する)
        /// </summary>
        ActualSize,
    }
}
