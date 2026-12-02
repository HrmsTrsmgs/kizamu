using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

/// <summary>プロジェクト保存先への追加要求を照合します。</summary>
static class ProjectRepositoryMocks
{
    /// <summary>一つの保存先に要求された登録を確認します。</summary>
    extension(Mock<IProjectRepository> self)
    {
        /// <summary>指定した名前のプロジェクトの追加が期待回数要求されたことを確認します。</summary>
        public void ShouldHaveReceivedProject(string name, Times times) =>
            self.Verify(it => it.Add(It.Is<Project>(project => project.Name == name)), times);
    }
}
