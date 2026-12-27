/// <summary>
/// - ImageCompareConstants.cs
/// - 2枚並べて比較するウィンドウに関する定数
/// </summary>


namespace Viewer.Constants
{
    /// <summary>
    /// 2枚並べて比較するウィンドウに関する定数
    /// </summary>
    public static class ImageCompareConstants
    {
        /// <summary>
        /// 2枚並べて比較するウィンドウのタイトル
        /// </summary>
        public const string ImageCompareWindowTitle = "2枚並べて比較";

        /// <summary>
        /// 最大化を解除したときのウィンドウの幅 (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int ImageCompareWindowWidth = 1280;

        /// <summary>
        /// 最大化を解除したときのウィンドウの高さ (表示倍率 100% のときのピクセル数。実際は表示倍率に合わせて拡大する)
        /// </summary>
        public const int ImageCompareWindowHeight = 800;

        /// <summary>
        /// 比較する画像の枚数 (チェックした画像がこの枚数のときだけ開ける)
        /// </summary>
        public const int ImageCompareCount = 2;

        /// <summary>
        /// 画像の情報の表示 ({0}: 幅、{1}: 高さ、{2}: ファイルサイズ、{3}: 撮影日時)
        /// </summary>
        public const string ImageInfoFormat = "{0} × {1} px  /  {2}  /  {3}";

        /// <summary>
        /// 拡大中かどうか・左右の表示が同じかどうかを判定するときの、スクロール位置の誤差の許容範囲
        /// </summary>
        public const double OffsetTolerance = 0.5;

        /// <summary>
        /// 「左を残す」「右を残す」の確認ダイアログのタイトル
        /// </summary>
        public const string KeepImageTitle = "残す画像を選ぶ";

        /// <summary>
        /// 「左を残す」「右を残す」の確認ダイアログのメッセージ
        /// ({0}: 残す画像のファイル名、{1}: 移動する画像のファイル名、{2}: 移動先の delete フォルダーのパス)
        /// </summary>
        public const string KeepImageConfirmFormat =
            "「{0}」を残して、「{1}」を\n{2} に移動します。よろしいですか？";
    }
}
