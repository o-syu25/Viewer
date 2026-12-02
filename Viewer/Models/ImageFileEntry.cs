/// <summary>
/// - ImageFileEntry.cs
/// - メインウィンドウで表示する画像ファイル1件分の情報
/// </summary>

using CommunityToolkit.Mvvm.ComponentModel;


namespace Viewer.Models
{
    /// <summary>
    /// メインウィンドウで表示する画像ファイル1件分の情報 (ファイル名一覧の1行分)
    /// フォルダーを開いたときにパスだけを先に集め、画像そのものは表示するときに読み込む
    /// 外部でリネームされたときは、同じ項目のままパスを差し替える (表示中の画像の判定とチェックを変えないため)
    /// </summary>
    public class ImageFileEntry : ObservableObject
    {
        /// <summary>
        /// ファイルのフルパス
        /// </summary>
        private string _path;

        /// <summary>
        /// ファイル名
        /// </summary>
        private string _name;

        /// <summary>
        /// チェックされているか
        /// </summary>
        private bool _isChecked;

        /// <summary>
        /// ファイルのフルパス
        /// </summary>
        public string Path
        {
            get => _path;
            private set => SetProperty(ref _path, value);
        }

        /// <summary>
        /// ファイル名 (ファイル名一覧に表示する)
        /// </summary>
        public string Name
        {
            get => _name;
            private set => SetProperty(ref _name, value);
        }

        /// <summary>
        /// チェックされているか (ファイル名一覧のチェックボックス・Space キーで切り替える。画面上だけの状態)
        /// </summary>
        public bool IsChecked
        {
            get => _isChecked;
            set => SetProperty(ref _isChecked, value);
        }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="path">ファイルのフルパス</param>
        public ImageFileEntry(string path)
        {
            _path = path;
            _name = System.IO.Path.GetFileName(path);
        }


        /// <summary>
        /// 外部でリネームされたときに、パスとファイル名を差し替える
        /// </summary>
        /// <param name="newPath">変更後のフルパス</param>
        public void Rename(string newPath)
        {
            Path = newPath;
            Name = System.IO.Path.GetFileName(newPath);
        }
    }
}
