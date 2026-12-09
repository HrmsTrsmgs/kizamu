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
    /// <summary>有効なトークンによって確認できる本人です。</summary>
    readonly User 本人 = new("first-user");
    /// <summary>本人のプロジェクト一覧との隔離を確認するための別の利用者です。</summary>
    readonly User 別の利用者 = new("second-user");
    /// <summary>本人の保存先に用意するプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "first-project");
    /// <summary>別の利用者の保存先に用意するプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "second-project");

    /// <summary>本人確認の結果をプロジェクトの操作作成元へ接続した検証対象です。</summary>
    readonly AuthenticatedProjectOperationsProvider tested;

    /// <summary>特定のテスト認証結果でだけ本人用のプロジェクト操作を取得できる前提を用意します。</summary>
    public AuthenticatedProjectOperationsProviderTests()
    {
        tested =
            new(
                CreateVerifier("valid-token", 本人.Id),
                new ProjectOperationsFactory(repositories));
    }

    /// <summary>有効なトークンで取得した操作から、本人のプロジェクトだけが返されることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task トークンを検証すると本人のプロジェクトだけを取得できます()
    {
        Arrange保存済みのプロジェクト(本人, 開発);
        Arrange保存済みのプロジェクト(別の利用者, 調査);

        var 本人の操作 = await tested.ForTokenAsync("valid-token");

        本人の操作.Should().NotBeNull();
        本人の操作.GetProjects().Should().Equal(new GetProjectResult("first-project", "開発"));
    }

    /// <summary>本人を確認できないトークンでは、プロジェクト操作が提供されないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人を確認できないトークンではプロジェクト操作を取得できません()
    {
        (await tested.ForTokenAsync("invalid-token")).Should().BeNull();
    }

    /// <summary>指定した利用者の保存先にプロジェクトを用意します。</summary>
    /// <param name="user">プロジェクトの保存先を識別する所有者。</param>
    /// <param name="project">その利用者の一覧で返すために追加するプロジェクト。</param>
    void Arrange保存済みのプロジェクト(User user, Project project) =>
        repositories.For(user).Add(project);
}
