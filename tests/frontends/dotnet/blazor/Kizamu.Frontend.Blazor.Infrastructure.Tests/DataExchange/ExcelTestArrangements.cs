using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// Excel の出力と取り込みのテストが共通で使う、ひな型と作業記録の準備です。
/// </summary>
static class ExcelTestArrangements
{
    /// <summary>
    /// 製品が配布する標準 Excel ひな型を読み取り用に開きます。
    /// </summary>
    /// <returns>標準ひな型を読み取るストリーム。</returns>
    public static FileStream ArrangeStandardTemplate()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));

    /// <summary>
    /// 1時間の、指定したプロジェクトに属する終了済みの作業記録を用意します。
    /// </summary>
    /// <param name="project">作業記録の所属先。</param>
    /// <param name="startedAt">開始日時。</param>
    /// <returns>用意した作業記録。</returns>
    public static TimeRecord ArrangeProjectRecord(Project project, DateTimeOffset startedAt)
        => new(Guid.NewGuid(), startedAt, startedAt.AddHours(1), project);
}
