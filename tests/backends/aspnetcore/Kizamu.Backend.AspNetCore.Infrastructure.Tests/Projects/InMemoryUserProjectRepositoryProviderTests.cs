using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

/// <summary>プロジェクトのメモリ保存先の所有者ごとの共有・分離と、並行登録・一覧取得の振る舞いを検証します。</summary>
public sealed class InMemoryUserProjectRepositoryProviderTests
{
    /// <summary>利用者ごとに保存先を要求し、その同一性と保存データを確認するためのプロバイダーです。</summary>
    readonly InMemoryUserProjectRepositoryProvider tested = new();
    /// <summary>同じ識別子で保存先を取り直す利用者です。</summary>
    readonly User 本人 = new("first-user");
    /// <summary>本人の保存先との隔離を検証するための別の利用者です。</summary>
    readonly User 別の利用者 = new("second-user");

    /// <summary>本人が登録する既定のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>別の利用者が登録する既定のプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");

    /// <summary>識別子が同じ別の利用者オブジェクトで要求しても、同一の保存先が返ることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者には同じ保存先が提供されます()
    {
        tested.For(本人).Should().BeSameAs(tested.For(new(本人.Id)));
    }

    /// <summary>異なる利用者識別子で要求すると、それぞれ独立した保存先が返ることを確かめます。</summary>
    [Fact]
    public void 別の利用者には異なる保存先が提供されます()
    {
        tested.For(本人).Should().NotBeSameAs(tested.For(別の利用者));
    }

    /// <summary>同じ識別子で利用者を作り直しても、以前に保存したプロジェクトの名前と識別子を取得できることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者の保存先から以前に登録したプロジェクトを取得できます()
    {
        tested.For(本人).Add(開発);

        tested.For(new(本人.Id)).All.Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("開発", "development"));
    }

    /// <summary>二人の利用者それぞれの保存先は、本人の登録した名前と識別子だけを含むことを確かめます。</summary>
    [Fact]
    public void 二人の利用者の保存先にはそれぞれ本人のプロジェクトだけが含まれます()
    {
        tested.For(本人).Add(開発);
        tested.For(別の利用者).Add(調査);

        tested.For(本人).All.Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("開発", "development"));
        tested.For(別の利用者).All.Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("調査", "research"));
    }

    /// <summary>同じ識別子で保存先を取り直して並行登録しても、成功したすべての登録の識別子を重複なく取得できることを確かめます。</summary>
    [Fact(Skip = "Issue #74 01: 同じ利用者への並行登録で登録内容が失われないことを検証する工程に着手するときに解除する")]
    public void 同じ識別子の利用者に並行してプロジェクトを登録するとすべての識別子が一度ずつ一覧に含まれます()
    {
        var プロジェクト = ArrangeFor同じ識別子の利用者に並行してプロジェクトを登録するとすべての識別子が一度ずつ一覧に含まれます(32);

        Parallel.ForEach(プロジェクト, project => tested.For(new(本人.Id)).Add(project));

        tested.For(本人).All.Select(it => it.Id).Should().BeEquivalentTo(プロジェクト.Select(it => it.Id));
    }

    /// <summary>互いに異なる識別子を持つ並行登録用のプロジェクトを生成します。</summary>
    /// <param name="count">登録するプロジェクトの件数。</param>
    /// <returns>指定件数の異なる識別子と名前を持つプロジェクト群。</returns>
    static Project[] ArrangeFor同じ識別子の利用者に並行してプロジェクトを登録するとすべての識別子が一度ずつ一覧に含まれます(int count) =>
        [.. from index in Enumerable.Range(0, count)
            select new Project($"プロジェクト{index}", $"project-{index}")];

    /// <summary>一覧取得と登録が並行しても、取得完了後の登録は取得済みの一覧に混入せず、取得時点の全件が登録順に得られることを確かめます。</summary>
    [Fact(Skip = "Issue #74 02: 01の並行登録の検証が完了してから、一覧取得のスナップショットを検証する工程で解除する")]
    public void 登録と一覧取得が並行しても取得時点の一貫したスナップショットが得られます()
    {
        tested.For(本人).Add(開発);
        IEnumerable<Project> 取得した一覧 = [];

        Parallel.Invoke(
            () => tested.For(new(本人.Id)).Add(調査),
            () => 取得した一覧 = tested.For(本人).All);
        tested.For(本人).Add(new("設計", "design"));

        var 一覧の識別子 = 取得した一覧.Select(it => it.Id).ToArray();
        一覧の識別子.Should().NotBeEmpty();
        一覧の識別子.Should().Equal(new[] { 開発.Id, 調査.Id }.Take(一覧の識別子.Length));
    }
}
