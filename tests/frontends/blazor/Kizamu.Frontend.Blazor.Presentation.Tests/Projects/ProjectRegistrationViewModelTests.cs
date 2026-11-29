using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

public sealed class ProjectRegistrationViewModelTests
{
    readonly List<Project> 登録されたプロジェクト = [];
    readonly ProjectRegistrationViewModel tested;

    public ProjectRegistrationViewModelTests() => tested = new(登録されたプロジェクト.Add);

    [Fact]
    public void プロジェクトの追加を始めると名前を入力するダイアログが開きます()
    {
        tested.Open();

        tested.IsOpen.Should().BeTrue();
    }

    [Fact]
    public void プロジェクトの追加をキャンセルすると追加ダイアログが閉じます()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        tested.Cancel();

        tested.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void プロジェクトの追加をキャンセルして開き直すと名前の入力欄は空です()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        tested.Cancel();
        tested.Open();

        tested.ProjectName.Should().BeEmpty();
    }

    [Fact]
    public void プロジェクトの追加をキャンセルすると登録先へプロジェクトは渡されません()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        tested.Cancel();

        登録されたプロジェクト.Should().BeEmpty();
    }

    [Fact]
    public void プロジェクトを登録すると入力した名前のプロジェクトを登録先へ渡します()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        tested.Register();

        登録されたプロジェクト.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
    }

    [Fact]
    public void 追加ダイアログでプロジェクトを登録するとダイアログが閉じます()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        tested.Register();

        tested.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です()
    {
        プロジェクトを登録しておく("プロジェクトA");

        tested.Open();

        tested.ProjectName.Should().BeEmpty();
    }

    void プロジェクトを登録しておく(string name)
    {
        名前を入力した追加ダイアログを開く(name);
        tested.Register();
    }

    void 名前を入力した追加ダイアログを開く(string name)
    {
        tested.Open();
        tested.ProjectName = name;
    }
}
