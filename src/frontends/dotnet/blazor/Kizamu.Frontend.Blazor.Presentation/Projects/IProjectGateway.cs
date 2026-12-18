using System.Collections.Immutable;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>ログインした利用者のプロジェクトを操作します。</summary>
public interface IProjectGateway
{
    /// <summary>ログインした利用者のプロジェクト一覧を取得します。</summary>
    /// <returns>取得した順序のプロジェクト一覧。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="ProjectListUnavailableException">通信でプロジェクト一覧を取得できなかった場合。</exception>
    Task<ImmutableArray<Project>> GetProjectsAsync();

    /// <summary>指定したプロジェクトの名前を変更します。</summary>
    /// <param name="project">名前を変更する登録済みプロジェクト。</param>
    /// <param name="name">変更後の名前。</param>
    /// <returns>名前変更要求の完了。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    Task RenameProjectAsync(Project project, string name);

    /// <summary>指定した名前のプロジェクトを登録します。</summary>
    /// <param name="name">登録する名前。</param>
    /// <returns>登録されたプロジェクト。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task<Project> RegisterProjectAsync(string name);
}
