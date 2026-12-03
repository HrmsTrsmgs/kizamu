using System.Collections.Immutable;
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
        var service = CreateWithListResponse(Task.FromResult(ImmutableArray<Project>.Empty));
        Mock.Get(service).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ReturnsAsync((string name) => new Project(name));
        return service;
    }

    /// <summary>一覧取得に指定の応答を返すサービスを作ります。登録への応答は設定しません。</summary>
    public static IProjectGateway CreateWithListResponse(Task<ImmutableArray<Project>> response)
    {
        var service = new Mock<IProjectGateway>().Object;
        service.RespondWithList(response);
        return service;
    }

    /// <summary>既存のプロジェクトサービスモックへの応答設定と要求の検証を行います。</summary>
    extension(IProjectGateway self)
    {
        /// <summary>一覧取得に指定した非同期応答を返すように設定します。</summary>
        public void RespondWithList(Task<ImmutableArray<Project>> response) =>
            Mock.Get(self).Setup(it => it.GetProjectsAsync()).Returns(response);

        /// <summary>指定した名前の登録要求に対して確定したプロジェクトを返します。</summary>
        public void RespondWithRegistration(string name, Project project) =>
            Mock.Get(self).Setup(it => it.RegisterProjectAsync(name)).ReturnsAsync(project);

        /// <summary>登録要求に対して指定の非同期応答を返します。</summary>
        public void RespondWithRegistration(Task<Project> response) =>
            Mock.Get(self).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).Returns(response);

        /// <summary>登録要求で指定した失敗を発生させます。</summary>
        public void FailRegistration(Exception error) =>
            Mock.Get(self).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ThrowsAsync(error);

        /// <summary>最初の登録を失敗させ、再試行には確定したプロジェクトを返します。</summary>
        public void RespondAfterRegistrationFailure(Exception error, Project project) =>
            Mock.Get(self).SetupSequence(it => it.RegisterProjectAsync(It.IsAny<string>()))
                .ThrowsAsync(error).ReturnsAsync(project);

        /// <summary>一覧を取得する要求が期待回数行われたことを確かめます。</summary>
        public void ShouldHaveReceivedListRequest(Times times) =>
            Mock.Get(self).Verify(it => it.GetProjectsAsync(), times);

        /// <summary>指定した名前の登録要求が期待回数行われ、他の登録要求はないことを確かめます。</summary>
        public void ShouldHaveReceivedRegistrationRequest(string name, Times times)
        {
            var mock = Mock.Get(self);
            mock.Verify(it => it.RegisterProjectAsync(name), times);
            mock.Verify(it => it.RegisterProjectAsync(It.IsAny<string>()), times);
        }
    }
}
