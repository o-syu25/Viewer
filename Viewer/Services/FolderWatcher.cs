/// <summary>
/// - FolderWatcher.cs
/// - 開いているフォルダーの変更 (追加・削除・リネーム) を監視するサービス
/// </summary>

using Microsoft.UI.Dispatching;

using Viewer.Models;

using static Viewer.Constants.FileConstants;


namespace Viewer.Services
{
    /// <summary>
    /// 開いているフォルダー直下のファイルの追加・削除・リネームを FileSystemWatcher で監視するサービス
    /// 変更の通知は別スレッドで届くため、ためておいて一定時間ごとにまとめ、UI スレッドで ChangesDetected を通知する
    /// 監視でエラーが起きた (通知を取りこぼした可能性がある) 場合は、ResyncRequested で一覧の再取得を依頼する
    /// </summary>
    public sealed class FolderWatcher : IDisposable
    {
        /// <summary>
        /// フォルダーの変更を監視する FileSystemWatcher
        /// </summary>
        private readonly FileSystemWatcher _watcher;

        /// <summary>
        /// 通知を UI スレッドで行うための DispatcherQueue
        /// </summary>
        private readonly DispatcherQueue _dispatcherQueue;

        /// <summary>
        /// ためておいた変更をまとめて通知するためのタイマー (UI スレッドで動く)
        /// </summary>
        private readonly DispatcherQueueTimer _flushTimer;

        /// <summary>
        /// 別スレッドから届く変更と、UI スレッドでの取り出しを排他にするためのロック
        /// </summary>
        private readonly object _lock = new();

        /// <summary>
        /// まだ通知していない変更 (届いた順)
        /// </summary>
        private readonly List<FolderChange> _pendingChanges = [];

        /// <summary>
        /// 一覧の再取得が必要か (監視でエラーが起きた場合)
        /// </summary>
        private bool _isResyncRequested = false;

        /// <summary>
        /// まとめて通知する予定があるか (タイマーを二重に動かさないために使う)
        /// </summary>
        private bool _isFlushScheduled = false;

        /// <summary>
        /// 通知を始めているか (Activate を呼ぶまでは変更をためておくだけにする)
        /// </summary>
        private bool _isActive = false;

        /// <summary>
        /// 破棄済みか
        /// </summary>
        private bool _isDisposed = false;

        /// <summary>
        /// ためておいた変更を、届いた順にまとめて通知する (UI スレッドで呼ばれる)
        /// </summary>
        public event Action<FolderWatcher, IReadOnlyList<FolderChange>>? ChangesDetected;

        /// <summary>
        /// 通知を取りこぼした可能性があるため、一覧の再取得を依頼する (UI スレッドで呼ばれる)
        /// </summary>
        public event Action<FolderWatcher>? ResyncRequested;


        /// <summary>
        /// コンストラクタ
        /// 指定したフォルダー直下の監視を始める (Activate を呼ぶまでは、変更をためておくだけで通知しない)
        /// フォルダーを監視できない場合は例外を投げる
        /// </summary>
        /// <param name="folderPath">監視するフォルダーのパス</param>
        /// <param name="dispatcherQueue">通知を行う UI スレッドの DispatcherQueue</param>
        public FolderWatcher(string folderPath, DispatcherQueue dispatcherQueue)
        {
            _dispatcherQueue = dispatcherQueue;

            // サブフォルダーは監視せず、ファイル名の変化 (追加・削除・リネーム) だけを受け取る
            _watcher = new FileSystemWatcher(folderPath)
            {
                IncludeSubdirectories = false,
                NotifyFilter = NotifyFilters.FileName,
                InternalBufferSize = FolderWatchBufferSize,
            };
            _watcher.Created += OnCreated;
            _watcher.Deleted += OnDeleted;
            _watcher.Renamed += OnRenamed;
            _watcher.Error += OnError;

            try
            {
                _watcher.EnableRaisingEvents = true;
            }
            catch (Exception)
            {
                _watcher.Dispose();
                throw;
            }

            // 連続した変更は、最初の変更から一定時間ためてからまとめて通知する
            _flushTimer = dispatcherQueue.CreateTimer();
            _flushTimer.Interval = TimeSpan.FromMilliseconds(FolderWatchDelayMilliseconds);
            _flushTimer.IsRepeating = false;
            _flushTimer.Tick += OnFlushTimerTick;
        }


        /// <summary>
        /// 変更の通知を始める (UI スレッドから呼ぶ)
        /// それまでにためておいた変更があれば、まとめて通知する
        /// </summary>
        public void Activate()
        {
            bool hasPending;
            lock (_lock)
            {
                _isActive = true;
                hasPending = _pendingChanges.Count > 0 || _isResyncRequested;
            }

            if (hasPending)
            {
                ScheduleFlush();
            }
        }


        /// <summary>
        /// 監視を終了して破棄する (UI スレッドから呼ぶ)
        /// </summary>
        public void Dispose()
        {
            lock (_lock)
            {
                if (_isDisposed)
                {
                    return;
                }

                _isDisposed = true;
                _pendingChanges.Clear();
            }

            _watcher.Created -= OnCreated;
            _watcher.Deleted -= OnDeleted;
            _watcher.Renamed -= OnRenamed;
            _watcher.Error -= OnError;
            _watcher.Dispose();

            _flushTimer.Stop();
            _flushTimer.Tick -= OnFlushTimerTick;
            ChangesDetected = null;
            ResyncRequested = null;
        }


        /// <summary>
        /// ファイルが追加されたときに、変更をためる (別スレッドで呼ばれる)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">変更の情報</param>
        private void OnCreated(object sender, FileSystemEventArgs e)
        {
            AddChange(new FolderChange(WatcherChangeTypes.Created, e.FullPath, null));
        }


        /// <summary>
        /// ファイルが削除されたとき (サブフォルダーへの移動を含む) に、変更をためる (別スレッドで呼ばれる)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">変更の情報</param>
        private void OnDeleted(object sender, FileSystemEventArgs e)
        {
            AddChange(new FolderChange(WatcherChangeTypes.Deleted, e.FullPath, null));
        }


        /// <summary>
        /// ファイルがリネームされたときに、変更をためる (別スレッドで呼ばれる)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">変更の情報</param>
        private void OnRenamed(object sender, RenamedEventArgs e)
        {
            AddChange(new FolderChange(WatcherChangeTypes.Renamed, e.FullPath, e.OldFullPath));
        }


        /// <summary>
        /// 監視でエラーが起きたとき (バッファーがあふれて通知を取りこぼしたなど) に、一覧の再取得を依頼する
        /// (別スレッドで呼ばれる)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="e">エラーの情報</param>
        private void OnError(object sender, ErrorEventArgs e)
        {
            lock (_lock)
            {
                _isResyncRequested = true;
            }

            ScheduleFlush();
        }


        /// <summary>
        /// 変更をためて、まとめて通知する予定を立てる
        /// </summary>
        /// <param name="change">届いた変更</param>
        private void AddChange(FolderChange change)
        {
            lock (_lock)
            {
                if (_isDisposed)
                {
                    return;
                }

                _pendingChanges.Add(change);
            }

            ScheduleFlush();
        }


        /// <summary>
        /// まとめて通知する予定が無ければ、UI スレッドでタイマーを動かす
        /// 通知を始めていない (Activate 前) 場合は、変更をためておくだけにする
        /// </summary>
        private void ScheduleFlush()
        {
            lock (_lock)
            {
                if (_isFlushScheduled || _isDisposed || !_isActive)
                {
                    return;
                }

                _isFlushScheduled = true;
            }

            // UI スレッドへ依頼できなかった場合 (終了処理中など) は、予定を取り消す
            // (予定ありのままにすると、次の変更からも通知の予定を立てなくなり、以後の通知が止まるため)
            if (!_dispatcherQueue.TryEnqueue(StartFlushTimer))
            {
                lock (_lock)
                {
                    _isFlushScheduled = false;
                }
            }
        }


        /// <summary>
        /// まとめて通知するまでのタイマーを動かす (UI スレッドで呼ばれる)
        /// </summary>
        private void StartFlushTimer()
        {
            if (_isDisposed)
            {
                return;
            }

            _flushTimer.Start();
        }


        /// <summary>
        /// 一定時間たったときに、ためておいた変更をまとめて通知する (UI スレッドで呼ばれる)
        /// エラーが起きていた場合は、監視をやり直してから一覧の再取得を依頼する (ためておいた変更は再取得に含まれる)
        /// </summary>
        /// <param name="sender">イベント発生元</param>
        /// <param name="args">イベント引数</param>
        private void OnFlushTimerTick(DispatcherQueueTimer sender, object args)
        {
            List<FolderChange> changes;
            bool isResyncRequested;
            lock (_lock)
            {
                if (_isDisposed)
                {
                    return;
                }

                changes = [.. _pendingChanges];
                _pendingChanges.Clear();
                isResyncRequested = _isResyncRequested;
                _isResyncRequested = false;
                _isFlushScheduled = false;
            }

            if (isResyncRequested)
            {
                RestartWatching();
                ResyncRequested?.Invoke(this);
                return;
            }

            if (changes.Count > 0)
            {
                ChangesDetected?.Invoke(this, changes);
            }
        }


        /// <summary>
        /// エラーで止まった監視をやり直す
        /// フォルダーが削除されたなどで監視できない場合は、そのまま止めておく
        /// </summary>
        private void RestartWatching()
        {
            try
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.EnableRaisingEvents = true;
            }
            catch (Exception)
            {
                // 監視を再開できない場合は、一覧の再取得だけを行う
            }
        }
    }
}
