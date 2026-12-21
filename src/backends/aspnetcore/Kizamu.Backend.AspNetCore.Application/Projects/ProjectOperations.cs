using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>一人の利用者のプロジェクトの登録、名前の変更、アーカイブ、一覧取得を行います。</summary>
/// <param name="repository">操作対象の利用者に対応する保存先。</param>
public sealed class ProjectOperations(IProjectRepository repository)
{
    /// <summary>指定された名前でプロジェクトを登録します。</summary>
    /// <param name="name">登録するプロジェクト名。</param>
    /// <returns>登録したプロジェクトの名前と発行した識別子。</returns>
    public RegisterProjectResult Register(string name)
    {
        var id = Guid.NewGuid().ToString();
        var project = new Project(name, id);
        repository.Add(project);
        return new RegisterProjectResult(id, project.Name);
    }

    /// <summary>保存済みのプロジェクトの名前を変更します。識別子は変えません。</summary>
    /// <param name="id">名前を変更するプロジェクトの保存済み識別子。</param>
    /// <param name="name">新しいプロジェクト名。</param>
    public void Rename(string id, string name) => repository.Replace(new Project(name, id));

    /// <summary>本人の保存済みプロジェクトのうち、指定された一件をアーカイブします。</summary>
    /// <param name="id">アーカイブするプロジェクトの識別子。</param>
    /// <exception cref="ProjectNotFoundException">本人の保存先に指定したプロジェクトがない場合。</exception>
    public void Archive(string id) =>
        repository.Replace((repository.All.SingleOrDefault(project => project.Id == id)
            ?? throw new ProjectNotFoundException()).Archive());

    /// <summary>利用者の保存先にあるプロジェクトを取得します。</summary>
    /// <returns>取得時点の名前と保存済み識別子の一覧。登録順で、プロジェクトがなければ空の配列。</returns>
    public GetProjectResult[] GetProjects() =>
        [.. from project in repository.All
            select new GetProjectResult(project.Id, project.Name)];
}
