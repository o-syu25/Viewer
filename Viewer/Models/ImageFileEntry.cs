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
        /// 撮影日時 (撮影日時順で並べ替えるときに読み込む。読み込んでいない・撮影日時が無い場合は null)
        /// </summary>
        public DateTimeOffset? DateTaken { get; private set; }

        /// <summary>
        /// 撮影日時を読み込んだか (撮影日時が無い画像も、読み込んだら true にして読み直さない)
        /// </summary>
        public bool IsDateTakenLoaded { get; private set; }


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


        /// <summary>
        /// 読み込んだ撮影日時を設定する
        /// </summary>
        /// <param name="dateTaken">撮影日時 (撮影日時が無い・読み込めなかった場合は null)</param>
        public void SetDateTaken(DateTimeOffset? dateTaken)
        {
            DateTaken = dateTaken;
            IsDateTakenLoaded = true;
        }


        /// <summary>
        /// 読み込んだ撮影日時を捨て、次に撮影日時順で並べ替えるときに読み直すようにする (最新の状態に更新したとき)
        /// </summary>
        public void ResetDateTaken()
        {
            DateTaken = null;
            IsDateTakenLoaded = false;
        }
    }
}
