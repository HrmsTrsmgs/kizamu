using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

/// <summary>Google の ID トークンを検証し、本人のプロジェクト操作を取得します。</summary>
/// <param name="verifier">ID トークンの検証器。</param>
/// <param name="projects">利用者の保存先に対応する操作の作成元。</param>
public sealed class AuthenticatedProjectOperationsProvider(
    GoogleIdTokenVerifier verifier,
    ProjectOperationsFactory projects)
{
    /// <summary>有効なトークンが示す利用者のプロジェクト操作を取得します。</summary>
    /// <param name="idToken">Google から取得した ID トークン。</param>
    /// <returns>本人のプロジェクト操作。トークンが無効な場合は null。</returns>
    public async Task<ProjectOperations?> ForTokenAsync(string idToken)
    {
        var user = await verifier.VerifyAsync(idToken);
        return user is null ? null : projects.For(user);
    }
}
