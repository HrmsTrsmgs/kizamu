using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

public sealed class ProjectRegistrationViewModelTests
{
    [Fact]
    public void プロジェクトの追加を始めると名前を入力するダイアログが開きます()
    {
        var tested = new ProjectRegistrationViewModel(_ => { });

        tested.Open();

        tested.IsOpen.Should().BeTrue();
    }

    public sealed class 名前入力済みのダイアログ
    {
        readonly List<Project> 登録されたプロジェクト = [];
        readonly ProjectRegistrationViewModel tested;

        public 名前入力済みのダイアログ()
        {
            tested = new(登録されたプロジェクト.Add);
            tested.Open();
            tested.ProjectName = "プロジェクトA";
        }

        [Fact]
        public void プロジェクトの追加をキャンセルすると追加ダイアログが閉じます()
        {
            tested.Cancel();

            tested.IsOpen.Should().BeFalse();
        }

        [Fact]
        public void プロジェクトの追加をキャンセルして開き直すと名前の入力欄は空です()
        {
            tested.Cancel();
            tested.Open();

            tested.ProjectName.Should().BeEmpty();
        }

        [Fact]
        public void プロジェクトの追加をキャンセルすると登録先へプロジェクトは渡されません()
        {
            tested.Cancel();

            登録されたプロジェクト.Should().BeEmpty();
        }

        [Fact]
        public void プロジェクトを登録すると入力した名前のプロジェクトを登録先へ渡します()
        {
            tested.Register();

            登録されたプロジェクト.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
        }

        [Fact]
        public void 追加ダイアログでプロジェクトを登録するとダイアログが閉じます()
        {
            tested.Register();

            tested.IsOpen.Should().BeFalse();
        }

        [Fact]
        public void プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です()
        {
            tested.Register();

            tested.Open();

            tested.ProjectName.Should().BeEmpty();
        }
    }
}
