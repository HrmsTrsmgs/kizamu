using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Moq;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

public sealed class ProjectRegistrationViewModelTests
{
    readonly List<Project> 登録されたプロジェクト = [];
    readonly ProjectRegistrationViewModel tested;

    public ProjectRegistrationViewModelTests() => tested = new(ProjectGatewayMocks.Create(), 登録されたプロジェクト.Add);

    [Fact]
    public async Task サーバーが登録したプロジェクトを登録先へ渡します()
    {
        var 登録結果 = new Project("登録済み");
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RegisterProjectAsync("プロジェクトA")).ReturnsAsync(登録結果);
        var registration = new ProjectRegistrationViewModel(gateway.Object, 登録されたプロジェクト.Add)
        {
            ProjectName = "プロジェクトA"
        };

        await registration.RegisterAsync();

        登録されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(登録結果);
    }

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
    public async Task プロジェクトを登録すると入力した名前のプロジェクトを登録先へ渡します()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        await tested.RegisterAsync();

        登録されたプロジェクト.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
    }

    [Fact]
    public async Task 追加ダイアログでプロジェクトを登録するとダイアログが閉じます()
    {
        名前を入力した追加ダイアログを開く("プロジェクトA");

        await tested.RegisterAsync();

        tested.IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です()
    {
        await プロジェクトを登録しておく("プロジェクトA");

        tested.Open();

        tested.ProjectName.Should().BeEmpty();
    }

    async Task プロジェクトを登録しておく(string name)
    {
        名前を入力した追加ダイアログを開く(name);
        await tested.RegisterAsync();
    }

    void 名前を入力した追加ダイアログを開く(string name)
    {
        tested.Open();
        tested.ProjectName = name;
    }
}
