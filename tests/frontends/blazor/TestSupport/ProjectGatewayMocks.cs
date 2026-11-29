using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Moq;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>通信なしでプロジェクトの登録を行うテスト用サービスを提供します。</summary>
public static class ProjectGatewayMocks
{
    /// <summary>登録した名前を持つプロジェクトを返すサービスを作ります。</summary>
    /// <returns>プロジェクト登録サービス。</returns>
    public static IProjectGateway Create()
    {
        var service = new Mock<IProjectGateway>();
        service.Setup(it => it.GetProjectsAsync()).ReturnsAsync([]);
        service.Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ReturnsAsync((string name) => new Project(name));
        return service.Object;
    }
}
