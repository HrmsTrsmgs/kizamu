using AwesomeAssertions;
using Kizamu.Domain;

namespace Kizamu.Domain.Tests;

/// <summary>作業記録の重複時間の按分を検証します。</summary>
public sealed class TimeRecordApportionmentTests
{
    /// <summary>9時から11時までの開発の記録です。</summary>
    readonly TimeRecord 開発の記録 = Arrange記録("開発", Arrange時刻(9), Arrange時刻(11));

    /// <summary>10時から12時までの設計の記録です。</summary>
    readonly TimeRecord 設計の記録 = Arrange記録("設計", Arrange時刻(10), Arrange時刻(12));

    /// <summary>異なるプロジェクトの記録が部分的に重なると、その区間を均等に分け、元の記録を保持します。</summary>
    [Fact]
    public void 異なるプロジェクトの記録が部分的に重なると重複区間を均等に按分します()
    {
        var 按分結果 = TimeRecordApportionment.Calculate([開発の記録, 設計の記録]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 開発の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(90));
        按分結果.Should().ContainSingle(it => it.Record == 設計の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(90));
    }

    /// <summary>重なり方が途中で変わる二件の記録について、各記録が進行していた時間帯とその間に並行した記録の数を、時系列で取り出せます。</summary>
    [Fact]
    public void 重なり方が途中で変わる記録の時間帯ごとの並行数を時系列で取得できます()
    {
        var 按分結果 = TimeRecordApportionment.Calculate([開発の記録, 設計の記録]);

        按分結果.Should().ContainSingle(it => it.Record == 開発の記録).Which.Periods.Should().Equal(
            new TimeRecordApportionmentPeriod(Arrange時刻(9), Arrange時刻(10), 1),
            new TimeRecordApportionmentPeriod(Arrange時刻(10), Arrange時刻(11), 2));
        按分結果.Should().ContainSingle(it => it.Record == 設計の記録).Which.Periods.Should().Equal(
            new TimeRecordApportionmentPeriod(Arrange時刻(10), Arrange時刻(11), 2),
            new TimeRecordApportionmentPeriod(Arrange時刻(11), Arrange時刻(12), 1));
    }

    /// <summary>三件の記録が同時に進行していた時間帯の並行数が、三件分の3になることを検証します。</summary>
    [Fact]
    public void 三件の記録が重なる時間帯の並行数は3になります()
    {
        var 確認の記録 = Arrange記録("確認", Arrange時刻(10, 15), Arrange時刻(10, 45));

        var 按分結果 = TimeRecordApportionment.Calculate([開発の記録, 設計の記録, 確認の記録]);

        按分結果.Should().ContainSingle(it => it.Record == 確認の記録).Which.Periods.Should().Equal(
            new TimeRecordApportionmentPeriod(Arrange時刻(10, 15), Arrange時刻(10, 45), 3));
    }

    /// <summary>他の記録と重ならない単独の記録の時間帯が、記録全体の一件で並行数1になることを検証します。</summary>
    [Fact]
    public void 単独の記録は記録全体を並行数1の一つの時間帯として取得できます()
    {
        var 按分結果 = TimeRecordApportionment.Calculate([開発の記録]);

        按分結果.Should().ContainSingle().Which.Periods.Should().Equal(
            new TimeRecordApportionmentPeriod(Arrange時刻(9), Arrange時刻(11), 1));
    }

    /// <summary>三件の記録をまとめて計算し、二件が重なる区間は二等分、三件が重なる区間は三等分した各記録の合計時間を検証します。</summary>
    [Fact]
    public void 部分的に重なる三件の記録をまとめて計算すると各区間を重なった記録で均等に按分します()
    {
        var 確認の記録 = Arrange記録("確認", Arrange時刻(10, 15), Arrange時刻(10, 45));

        var 按分結果 = TimeRecordApportionment.Calculate([開発の記録, 設計の記録, 確認の記録]);

        按分結果.Should().HaveCount(3);
        按分結果.Should().ContainSingle(it => it.Record == 開発の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(85));
        按分結果.Should().ContainSingle(it => it.Record == 設計の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(85));
        按分結果.Should().ContainSingle(it => it.Record == 確認の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(10));
    }

    /// <summary>時間の重ならない二件の記録を按分すると、間の空き時間はどの記録にも計上せず、各記録に自分の時間だけを計上することを検証します。</summary>
    [Fact]
    public void 時間の重ならない二件の記録を按分すると空き時間を除いて各記録に自分の時間を計上します()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(10));
        var 記録B = Arrange記録("B", Arrange時刻(11), Arrange時刻(12));

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 記録B]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(60));
        按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(60));
    }

    /// <summary>異なるプロジェクトの同じ時間帯の記録を均等に分けます。</summary>
    [Fact(Skip = "均等按分 1: 独立したサイクルで確認するため保留。完全に重なる記録の計算に着手するときに解除する")]
    public void 異なるプロジェクトの二件が完全に重なると各記録に半分ずつ計上します()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(10));
        var 記録B = Arrange記録("B", Arrange時刻(9), Arrange時刻(10));

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 記録B]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(30));
        按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(30));
    }

    /// <summary>一方に含まれる記録は重なる時間を分け、外側の記録は単独時間も計上します。</summary>
    [Fact(Skip = "均等按分 2: 独立したサイクルで確認するため保留。一方が他方に含まれる記録の計算に着手するときに解除する")]
    public void 二件の一方が他方に含まれると重なる区間だけを均等に按分します()
    {
        var 外側の記録 = Arrange記録("A", Arrange時刻(9), Arrange時刻(12));
        var 内側の記録 = Arrange記録("B", Arrange時刻(10), Arrange時刻(11));

        var 按分結果 = TimeRecordApportionment.Calculate([外側の記録, 内側の記録]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 外側の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(150));
        按分結果.Should().ContainSingle(it => it.Record == 内側の記録).Which.Duration.Should().Be(TimeSpan.FromMinutes(30));
    }

    /// <summary>入力順を逆にしても各記録に対応する時間帯と並行数を取得できます。</summary>
    [Fact(Skip = "均等按分 3: 独立したサイクルで確認するため保留。入力順を入れ替えた記録と結果の対応の確認に着手するときに解除する")]
    public void 部分的に重なる記録の入力順を入れ替えても各記録の時間帯を取得できます()
    {
        var 按分結果 = TimeRecordApportionment.Calculate([設計の記録, 開発の記録]);

        按分結果.Should().ContainSingle(it => it.Record == 開発の記録).Which.Periods.Should().Equal(
            new TimeRecordApportionmentPeriod(Arrange時刻(9), Arrange時刻(10), 1),
            new TimeRecordApportionmentPeriod(Arrange時刻(10), Arrange時刻(11), 2));
        按分結果.Should().ContainSingle(it => it.Record == 設計の記録).Which.Periods.Should().Equal(
            new TimeRecordApportionmentPeriod(Arrange時刻(10), Arrange時刻(11), 2),
            new TimeRecordApportionmentPeriod(Arrange時刻(11), Arrange時刻(12), 1));
    }

    /// <summary>部分的に重なる二件について、重なる時間だけを指定した口数比で按分し、単独時間と元の記録を保ちます。</summary>
    [Fact(Skip = "重なりごとの配分 1: MVP後の配分指定です。二件の重なりの口数による按分に着手するときに解除する")]
    public void 重なる時間の口数を指定すると重なりだけをその比で按分します()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(11));
        var 記録B = Arrange記録("B", Arrange時刻(10), Arrange時刻(12));
        var 配分指定 =
            new OverlapApportionment(
                Arrange時刻(10),
                Arrange時刻(11),
                new Dictionary<Guid, int>
                {
                    [記録A.Id] = 1,
                    [記録B.Id] = 3
                });

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 記録B], [配分指定]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(75));
        按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(105));
    }

    /// <summary>一件の記録に相手と時間帯が異なる二つの配分指定が適用されることを検証します。</summary>
    [Fact(Skip = "重なりごとの配分 2: MVP後の配分指定です。相手が異なる複数の重なりへの個別指定に着手するときに解除する")]
    public void 同じ記録が異なる相手と重なる時間にはそれぞれの配分指定が適用されます()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(10));
        var 記録B = Arrange記録("B", Arrange時刻(9), Arrange時刻(11));
        var 記録C = Arrange記録("C", Arrange時刻(10), Arrange時刻(11));
        var AとBの配分指定 =
            new OverlapApportionment(
                Arrange時刻(9),
                Arrange時刻(10),
                new Dictionary<Guid, int>
                {
                    [記録A.Id] = 1,
                    [記録B.Id] = 3
                });
        var BとCの配分指定 =
            new OverlapApportionment(
                Arrange時刻(10),
                Arrange時刻(11),
                new Dictionary<Guid, int>
                {
                    [記録B.Id] = 1,
                    [記録C.Id] = 5
                });

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 記録B, 記録C], [AとBの配分指定, BとCの配分指定]);

        按分結果.Should().HaveCount(3);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(15));
        按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(55));
        按分結果.Should().ContainSingle(it => it.Record == 記録C).Which.Duration.Should().Be(TimeSpan.FromMinutes(50));
    }

    /// <summary>三件が同時に重なる時間を 1:2:3 の口数比で各記録に計上することを検証します。</summary>
    [Fact(Skip = "重なりごとの配分 3: MVP後の配分指定です。三件の重なりへの指定に着手するときに解除する")]
    public void 三件の記録が重なる時間に口数を指定すると各記録にその比で按分します()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(10));
        var 記録B = Arrange記録("B", Arrange時刻(9), Arrange時刻(10));
        var 記録C = Arrange記録("C", Arrange時刻(9), Arrange時刻(10));
        var 配分指定 =
            new OverlapApportionment(
                Arrange時刻(9),
                Arrange時刻(10),
                new Dictionary<Guid, int>
                {
                    [記録A.Id] = 1,
                    [記録B.Id] = 2,
                    [記録C.Id] = 3
                });

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 記録B, 記録C], [配分指定]);

        按分結果.Should().HaveCount(3);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(10));
        按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(20));
        按分結果.Should().ContainSingle(it => it.Record == 記録C).Which.Duration.Should().Be(TimeSpan.FromMinutes(30));
    }

    /// <summary>配分を指定した二件以外の記録も重なる時間だけ均等に戻ることを検証します。</summary>
    [Fact(Skip = "重なりごとの配分 4: MVP後の配分指定です。参加記録の組が途中で変わる条件に着手するときに解除する")]
    public void 重なりの一部に別の記録が加わると記録の組が変わった時間だけ均等に按分します()
    {
        var (記録A, 記録B, 配分指定) = Arrange9時から10時までの1対3の配分指定();
        var 記録C = Arrange記録("C", Arrange時刻(9, 15), Arrange時刻(9, 45));

        var 按分結果 = TimeRecordApportionment.Calculate([記録C, 記録B, 記録A], [配分指定]);

        按分結果.Should().HaveCount(3);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(new TimeSpan(0, 17, 30));
        按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(new TimeSpan(0, 32, 30));
        按分結果.Should().ContainSingle(it => it.Record == 記録C).Which.Duration.Should().Be(TimeSpan.FromMinutes(10));
    }

    /// <summary>計算対象から第三の記録を除外して再計算すると、残った二件に元の口数比が適用されることを検証します。</summary>
    [Fact(Skip = "重なりごとの配分 5: MVP後の配分指定です。以前の組に戻ったときの指定の再適用に着手するときに解除する")]
    public void 第三の記録を計算対象から除外すると元の記録の組に配分指定が再び適用されます()
    {
        var (記録A, 記録B, 配分指定) = Arrange9時から10時までの1対3の配分指定();
        var 記録C = Arrange記録("C", Arrange時刻(9, 15), Arrange時刻(9, 45));
        IEnumerable<TimeRecord> 記録一覧 = [記録A, 記録B, 記録C];
        IEnumerable<OverlapApportionment> 配分指定一覧 = [配分指定];

        var 最初の按分結果 = TimeRecordApportionment.Calculate(記録一覧, 配分指定一覧);
        最初の按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(new TimeSpan(0, 32, 30));

        var 再按分結果 = TimeRecordApportionment.Calculate(記録一覧.Where(it => it.Id != 記録C.Id), 配分指定一覧);

        再按分結果.Should().HaveCount(2);
        再按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(15));
        再按分結果.Should().ContainSingle(it => it.Record == 記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(45));
    }

    /// <summary>同じ識別子の記録の開始時刻が遅くなると、指定した時間帯のうち実際に重なる時間だけに口数比を適用します。</summary>
    [Fact(Skip = "重なりごとの配分 6: MVP後の配分指定です。同じ記録の開始が遅くなる場合の指定の適用に着手するときに解除する")]
    public void 指定対象の記録の開始を遅らせると実際に重なる時間だけに指定が適用されます()
    {
        var (記録A, 記録B, 配分指定) = Arrange9時から10時までの1対3の配分指定();
        var 訂正後の記録B = new TimeRecord(記録B.Id, Arrange時刻(9, 12), 記録B.EndedAt, 記録B.Project);

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 訂正後の記録B], [配分指定]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(24));
        按分結果.Should().ContainSingle(it => it.Record == 訂正後の記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(36));
    }

    /// <summary>同じ識別子の記録の開始時刻が早くなっても、指定された時間帯だけが口数比で配分されることを検証します。</summary>
    [Fact(Skip = "重なりごとの配分 7: MVP後の配分指定です。指定した時間帯の外を均等に按分する条件に着手するときに解除する")]
    public void 指定対象の記録の開始を早めても指定した時間帯の外では均等に按分します()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(11));
        var 記録B = Arrange記録("B", Arrange時刻(10), Arrange時刻(11));
        var 配分指定 =
            new OverlapApportionment(
                Arrange時刻(10),
                Arrange時刻(11),
                new Dictionary<Guid, int>
                {
                    [記録A.Id] = 1,
                    [記録B.Id] = 3
                });
        var 訂正後の記録B = new TimeRecord(記録B.Id, Arrange時刻(9, 40), 記録B.EndedAt, 記録B.Project);

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 訂正後の記録B], [配分指定]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(65));
        按分結果.Should().ContainSingle(it => it.Record == 訂正後の記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(55));
    }

    /// <summary>指定した組の一件が同じ時間帯・プロジェクトでも異なる識別子の記録に置き換わると、元の配分指定を使わず全件を均等に按分します。</summary>
    [Fact(Skip = "重なりごとの配分 8: MVP後の配分指定です。参加記録の識別子が変わる場合の照合に着手するときに解除する")]
    public void 指定した組の一件が別の識別子の記録に変わると元の指定を使わず全件を均等に按分します()
    {
        var (記録A, 記録B, 配分指定) = Arrange9時から10時までの1対3の配分指定();
        var 別の記録B = new TimeRecord(Guid.NewGuid(), 記録B.StartedAt, 記録B.EndedAt, 記録B.Project);

        var 按分結果 = TimeRecordApportionment.Calculate([記録A, 別の記録B], [配分指定]);

        按分結果.Should().HaveCount(2);
        按分結果.Should().ContainSingle(it => it.Record == 記録A).Which.Duration.Should().Be(TimeSpan.FromMinutes(30));
        按分結果.Should().ContainSingle(it => it.Record == 別の記録B).Which.Duration.Should().Be(TimeSpan.FromMinutes(30));
    }

    /// <summary>9時から10時まで重なる二件の記録と、その時間帯の A:B=1:3 の配分指定をテストごとに作ります。</summary>
    static (TimeRecord 記録A, TimeRecord 記録B, OverlapApportionment 配分指定) Arrange9時から10時までの1対3の配分指定()
    {
        var 記録A = Arrange記録("A", Arrange時刻(9), Arrange時刻(10));
        var 記録B = Arrange記録("B", Arrange時刻(9), Arrange時刻(10));

        var 配分指定 =
            new OverlapApportionment(
                Arrange時刻(9),
                Arrange時刻(10),
                new Dictionary<Guid, int>
                {
                    [記録A.Id] = 1,
                    [記録B.Id] = 3
                });

        return (記録A, 記録B, 配分指定);
    }

    /// <summary>指定されたプロジェクトと時間帯を持つ独立した終了済みの作業記録を作ります。</summary>
    static TimeRecord Arrange記録(string プロジェクト名, DateTimeOffset 開始時刻, DateTimeOffset 終了時刻) =>
        new(Guid.NewGuid(), 開始時刻, 終了時刻, new Project(プロジェクト名));

    /// <summary>配分を検証する各時刻の基準日とUTCオフセットをそろえます。</summary>
    static DateTimeOffset Arrange時刻(int 時, int 分 = 0) => new(2026, 8, 1, 時, 分, 0, TimeSpan.Zero);
}
