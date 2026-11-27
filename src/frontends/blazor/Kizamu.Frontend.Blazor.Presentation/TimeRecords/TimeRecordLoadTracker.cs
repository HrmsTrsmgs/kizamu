using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>取得中の一覧ごとに、その応答へ引き継ぐ記録操作の結果を保持します。</summary>
internal sealed class TimeRecordLoadTracker
{
    readonly HashSet<LoadScope> currentLoads = [];

    /// <summary>この時点から応答が届くまでの操作を追跡します。</summary>
    public LoadScope Begin()
    {
        var load = new LoadScope(this);
        currentLoads.Add(load);
        return load;
    }

    /// <summary>操作の確定時点で応答待ちの一覧すべてにその結果を渡します。</summary>
    public void RecordUpdate(TimeRecord record)
    {
        foreach (var load in currentLoads)
        {
            load.RecordUpdate(record);
        }
    }

    /// <summary>失敗後の状態を再取得する前に、それ以前の一覧応答を反映対象から外します。</summary>
    public void Invalidate() => currentLoads.Clear();

    /// <summary>一回の一覧取得に対応する操作履歴。取得を終えたら追跡を終了します。</summary>
    internal sealed class LoadScope(TimeRecordLoadTracker owner) : IDisposable
    {
        readonly List<TimeRecord> updates = [];

        /// <summary>この取得の応答を画面に反映できるかどうかを取得します。</summary>
        public bool IsCurrent => owner.currentLoads.Contains(this);

        /// <summary>取得中に確定した順序で操作結果を取得します。</summary>
        public IReadOnlyList<TimeRecord> Updates => updates;

        internal void RecordUpdate(TimeRecord record) => updates.Add(record);

        /// <inheritdoc />
        public void Dispose() => owner.currentLoads.Remove(this);
    }
}
