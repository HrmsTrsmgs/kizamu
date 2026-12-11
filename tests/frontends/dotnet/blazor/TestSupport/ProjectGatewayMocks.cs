using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Moq;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>通信なしでプロジェクトの登録を行うテスト用サービスを提供します。</summary>
public static class ProjectGatewayMocks
{
    /// <summary>一覧には空の配列を返し、登録した名前のプロジェクトを返すテスト用サービスを作ります。</summary>
    /// <returns>指定した名前の登録が成功し、一覧は空のテスト用プロジェクトサービス。</returns>
    public static IProjectGateway Create()
    {
        var service = CreateWithListResponse(Task.FromResult(ImmutableArray<Project>.Empty));
        Mock.Get(service).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ReturnsAsync((string name) => new Project(name));
        return service;
    }

    /// <summary>一覧取得に指定の応答を返すサービスを作ります。登録への応答は設定しません。</summary>
    /// <param name="response">プロジェクト一覧取得へ返すタスク。保留・失敗・正常応答を指定できます。</param>
    /// <returns>指定の一覧応答だけを設定したテスト用プロジェクトサービス。</returns>
    public static IProjectGateway CreateWithListResponse(Task<ImmutableArray<Project>> response)
    {
        var service = new Mock<IProjectGateway>().Object;
        service.RespondWithList(response);
        return service;
    }

    /// <summary>既存のテスト用プロジェクトサービスで、返す応答と要求の回数を設定・照合します。</summary>
    /// <param name="self">応答の差し替えと要求履歴の確認を行う、Moq で生成したプロジェクトサービス。</param>
    extension(IProjectGateway self)
    {
        /// <summary>一覧取得に指定した非同期応答を返すように設定します。</summary>
        /// <param name="response">一覧取得要求に対してそのまま返すタスク。</param>
        public void RespondWithList(Task<ImmutableArray<Project>> response) =>
            Mock.Get(self).Setup(it => it.GetProjectsAsync()).Returns(response);

        /// <summary>指定した名前の登録要求に対して確定したプロジェクトを返します。</summary>
        /// <param name="name">確定したプロジェクトを返す登録要求の名前。</param>
        /// <param name="project">指定の名前による登録のサーバー側確定結果。</param>
        public void RespondWithRegistration(string name, Project project) =>
            Mock.Get(self).Setup(it => it.RegisterProjectAsync(name)).ReturnsAsync(project);

        /// <summary>登録要求に対して指定の非同期応答を返します。</summary>
        /// <param name="response">登録要求にそのまま返すタスク。未完了なら登録応答を保留できます。</param>
        public void RespondWithRegistration(Task<Project> response) =>
            Mock.Get(self).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).Returns(response);

        /// <summary>登録要求で指定した失敗を発生させます。</summary>
        /// <param name="error">プロジェクト登録要求で返す例外。</param>
        public void FailRegistration(Exception error) =>
            Mock.Get(self).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ThrowsAsync(error);

        /// <summary>最初の登録を失敗させ、再試行には確定したプロジェクトを返します。</summary>
        /// <param name="error">最初の登録要求に対して返す例外。</param>
        /// <param name="project">二度目の登録要求が成功したときに返す確定プロジェクト。</param>
        public void RespondAfterRegistrationFailure(Exception error, Project project) =>
            Mock.Get(self).SetupSequence(it => it.RegisterProjectAsync(It.IsAny<string>()))
                .ThrowsAsync(error).ReturnsAsync(project);

        /// <summary>一覧を取得する要求が期待回数行われたことを確かめます。</summary>
        /// <param name="times">プロジェクト一覧の取得が要求される回数。</param>
        public void ShouldHaveReceivedListRequest(Times times) =>
            Mock.Get(self).Verify(it => it.GetProjectsAsync(), times);

        /// <summary>指定した名前の登録要求が期待回数行われ、他の登録要求はないことを確かめます。</summary>
        /// <param name="name">すべての登録要求が指定していることを期待するプロジェクト名。</param>
        /// <param name="times">指定名の登録要求と登録要求全体の両方に期待する回数。</param>
        public void ShouldHaveReceivedRegistrationRequest(string name, Times times)
        {
            var mock = Mock.Get(self);
            mock.Verify(it => it.RegisterProjectAsync(name), times);
            mock.Verify(it => it.RegisterProjectAsync(It.IsAny<string>()), times);
        }
    }
}
