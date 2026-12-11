using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

/// <summary>プロジェクトの HTTP テストに、利用者ごとの保存済みプロジェクトの準備を提供します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
public abstract class ProjectEndpointTestBase(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : AuthenticatedEndpointTestBase(factory, signingKey)
{
    /// <summary>指定利用者の保存済みプロジェクトを用意します。</summary>
    /// <param name="user">用意したプロジェクトの所有者となる利用者識別子。</param>
    /// <param name="project">保存済みとして用意するプロジェクト。</param>
    protected void Arrange保存済みのプロジェクト(string user, Project project) =>
        ConfiguredFactory.Services.GetRequiredService<IUserProjectRepositoryProvider>().For(new User(user)).Add(project);
}
