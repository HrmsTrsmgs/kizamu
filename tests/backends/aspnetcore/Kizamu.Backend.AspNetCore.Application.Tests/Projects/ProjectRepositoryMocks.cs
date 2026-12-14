using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

/// <summary>プロジェクト保存先への追加・置き換え要求を照合します。</summary>
static class ProjectRepositoryMocks
{
    /// <summary>一つの保存先に要求された登録と置き換えを確認します。</summary>
    /// <param name="self">追加・置き換え要求の履歴を検証するプロジェクト保存先のモック。</param>
    extension(Mock<IProjectRepository> self)
    {
        /// <summary>指定した名前のプロジェクトの追加が期待回数要求されたことを確認します。</summary>
        /// <param name="name">追加されたプロジェクトに期待する名前。</param>
        /// <param name="times">その名前を持つプロジェクトの追加要求に期待する回数。</param>
        public void ShouldHaveReceivedProject(string name, Times times) =>
            self.Verify(it => it.Add(It.Is<Project>(project => project.Name == name)), times);

        /// <summary>指定した名前と識別子のプロジェクトによる置き換えが期待回数要求されたことを確認します。</summary>
        /// <param name="name">置き換え後のプロジェクトに期待する名前。</param>
        /// <param name="id">置き換え後のプロジェクトに期待する識別子。</param>
        /// <param name="times">その名前と識別子を持つプロジェクトによる置き換え要求に期待する回数。</param>
        public void ShouldHaveReplacedProject(string name, string id, Times times) =>
            self.Verify(it => it.TryReplace(It.Is<Project>(project => project.Name == name && project.Id == id)), times);
    }
}
