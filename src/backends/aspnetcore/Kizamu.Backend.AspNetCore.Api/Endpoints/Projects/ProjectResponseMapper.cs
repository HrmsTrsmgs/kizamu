using Kizamu.Api.Contracts;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>プロジェクト操作の結果を、公開する名前と識別子を持つ HTTP 応答へ変換します。</summary>
[Mapper]
static partial class ProjectResponseMapper
{
    /// <summary>一覧の各要素を変換します。識別子がなければ null を保ちます。</summary>
    /// <param name="result">一覧取得結果の一件分の名前と保存済み識別子。</param>
    /// <returns>一覧の一要素として送信するHTTP応答データ。</returns>
    internal static partial ProjectResponse ToResponse(GetProjectResult result);

    /// <summary>登録したプロジェクトの名前と割り当てた識別子を応答に含めます。</summary>
    /// <param name="result">プロジェクトの登録操作が確定した結果。</param>
    /// <returns>登録したプロジェクトのHTTP応答データ。</returns>
    internal static partial ProjectResponse ToResponse(RegisterProjectResult result);
}
