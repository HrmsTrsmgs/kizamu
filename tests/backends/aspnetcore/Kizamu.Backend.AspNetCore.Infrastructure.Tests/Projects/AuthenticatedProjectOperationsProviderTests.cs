using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

using static Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication.AuthenticatedOperationsTestSupport;

/// <summary>トークンで確認した本人に対応するプロジェクト操作が生成されることを検証します。</summary>
public sealed class AuthenticatedProjectOperationsProviderTests
{
    /// <summary>他の利用者のプロジェクトと区別して本人の保存先を用意します。</summary>
    readonly InMemoryUserProjectRepositoryProvider repositories = new();
    /// <summary>本人確認の結果をプロジェクトの操作作成元へ接続した検証対象です。</summary>
    readonly AuthenticatedProjectOperationsProvider tested;

    /// <summary>特定のトークンだけから本人を確認できる検証器を用意します。</summary>
    public AuthenticatedProjectOperationsProviderTests()
    {
        tested =
            new(
                CreateVerifier("valid-token", "first-user"),
                new ProjectOperationsFactory(repositories));
    }

    /// <summary>有効なトークンで取得した操作から、本人のプロジェクトだけが返されることを確かめます。</summary>
    [Fact]
    public async Task トークンを検証すると本人のプロジェクトだけを取得できる()
    {
        repositories.For(new("first-user")).Add(new Project("開発", "first-project"));
        repositories.For(new("second-user")).Add(new Project("調査", "second-project"));

        var 本人の操作 = await tested.ForTokenAsync("valid-token");

        本人の操作.Should().NotBeNull();
        本人の操作.GetProjects().Should().Equal(new GetProjectResult("first-project", "開発"));
    }

    /// <summary>本人を確認できないトークンでは、プロジェクト操作が提供されないことを確かめます。</summary>
    [Fact]
    public async Task 本人を確認できないトークンではプロジェクト操作を取得できない()
    {
        (await tested.ForTokenAsync("invalid-token")).Should().BeNull();
    }
}
