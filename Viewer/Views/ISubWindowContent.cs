/// <summary>
/// - ISubWindowContent.cs
/// - SubWindow に貼り付ける UserControl が実装するインターフェース
/// </summary>


namespace Viewer.Views
{
    /// <summary>
    /// SubWindow に貼り付ける UserControl が実装するインターフェース
    /// SubWindow からウィンドウハンドルを受け取り、SubWindow へ閉じる依頼を出す
    /// </summary>
    public interface ISubWindowContent
    {
        /// <summary>
        /// ウィンドウを閉じるよう SubWindow に依頼する
        /// </summary>
        event EventHandler? CloseRequested;


        /// <summary>
        /// SubWindow に貼り付けられたときに呼ばれる
        /// フォルダー選択ダイアログなど、ウィンドウハンドルが必要な処理で使う
        /// </summary>
        /// <param name="windowHandle">貼り付け先のウィンドウハンドル</param>
        void OnAttached(nint windowHandle);
    }
}
