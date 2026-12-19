using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.DataExchange;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

/// <summary>Excel取り込みの画面テストとモデルテストで共用する保存先の準備です。</summary>
static class ExcelImportTestSupport
{
    /// <summary>追記要求を受け取れる保存先を用意します。保存要求の内容を呼び出しごとに記録します。</summary>
    /// <returns>追記要求を受け取る保存先と、渡されたプロジェクトおよび作業記録の組の一覧。</returns>
    public static (IDataImportGateway Gateway,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> Requests)
        Arrange追記要求の受け取り()
    {
        List<(IReadOnlyCollection<Project>, IReadOnlyList<TimeRecord>)> 保存要求 = [];
        var gateway = new Mock<IDataImportGateway>(MockBehavior.Strict);
        gateway.Setup(it => it.AppendAsync(
                It.IsAny<IReadOnlyCollection<Project>>(), It.IsAny<IReadOnlyList<TimeRecord>>()))
            .Callback<IReadOnlyCollection<Project>, IReadOnlyList<TimeRecord>>(
                (projects, records) => 保存要求.Add((projects, records)))
            .Returns(Task.CompletedTask);
        return (gateway.Object, 保存要求);
    }
}
