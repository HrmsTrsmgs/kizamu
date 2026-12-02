using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

public sealed class ProjectTabsViewModelTests
{
    readonly ProjectTabsViewModel tested = new();

    [Fact]
    public void プロジェクトを選ぶとそのタブが選択され未指定タブを選ぶと選択対象は未指定に戻ります()
    {
        var プロジェクト = new Project("プロジェクトA");

        tested.SelectProject(プロジェクト);

        tested.SelectedProject.Should().BeSameAs(プロジェクト);

        tested.SelectProject(null);

        tested.SelectedProject.Should().BeNull();
    }

    [Fact]
    public void 登録したプロジェクトは未指定タブの後ろに登録順で並びます()
    {
        三件のプロジェクトを登録する();

        tested.Tabs.Select(it => it?.Name).Should().Equal(null, "プロジェクトA", "プロジェクトB", "プロジェクトC");
    }

    /// <summary>未指定タブだけがあるときは、そのタブの位置が左右どちらの移動先にもなります。</summary>
    [Fact]
    public void 未指定タブしかない場合は前後どちらの移動先も未指定タブです()
    {
        tested.Tabs.Should().ContainSingle().Which.Should().BeNull();

        tested.GetPreviousTabIndex(0).Should().Be(0);
        tested.GetNextTabIndex(0).Should().Be(0);
    }

    /// <summary>次の位置は押下元を起点にし、末尾からは先頭へ戻ります。</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 0)]
    public void 次のタブは表示順で一つ後で末尾の次は未指定タブです(int focusedIndex, int nextIndex)
    {
        三件のプロジェクトを登録する();

        tested.GetNextTabIndex(focusedIndex).Should().Be(nextIndex);
    }

    /// <summary>前の位置は押下元を起点にし、先頭からは末尾へ戻ります。</summary>
    [Theory]
    [InlineData(2, 1)]
    [InlineData(0, 3)]
    public void 前のタブは表示順で一つ前で未指定タブの前は末尾です(int focusedIndex, int previousIndex)
    {
        三件のプロジェクトを登録する();

        tested.GetPreviousTabIndex(focusedIndex).Should().Be(previousIndex);
    }

    /// <summary>未指定タブの後ろに、登録した三件のタブが並ぶ状態を用意します。</summary>
    void 三件のプロジェクトを登録する()
    {
        foreach (var name in new[] { "プロジェクトA", "プロジェクトB", "プロジェクトC" })
        {
            tested.Registration.ProjectName = name;
            tested.Registration.Register();
        }
    }
}
