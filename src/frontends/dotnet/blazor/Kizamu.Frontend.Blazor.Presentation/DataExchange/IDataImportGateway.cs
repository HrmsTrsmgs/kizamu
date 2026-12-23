using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.DataExchange;

/// <summary>ログインした本人のデータを取り込む保存操作です。</summary>
public interface IDataImportGateway
{
    /// <summary>本人の既存データに、新しいプロジェクトと作業記録を一括で追記します。</summary>
    /// <param name="projects">追加する登録プロジェクト。</param>
    /// <param name="timeRecords">追加する作業記録。所属先は追加するプロジェクトを参照します。</param>
    /// <returns>両方の追加が完了したことを示すタスク。</returns>
    /// <remarks>保存先で一括保存が途中で失敗した場合は、本人のプロジェクトと作業記録の両方を取り込み前の状態に保ちます。</remarks>
    Task AppendAsync(IReadOnlyCollection<Project> projects, IReadOnlyList<TimeRecord> timeRecords);
}
