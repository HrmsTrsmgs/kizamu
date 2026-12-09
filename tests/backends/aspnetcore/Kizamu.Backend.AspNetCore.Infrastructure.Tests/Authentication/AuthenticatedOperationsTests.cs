using AwesomeAssertions;
using Google.Apis.Auth;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication;

using static Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication.AuthenticatedOperationsTestSupport;

/// <summary>トークンによる本人確認と、本人用の操作を作る処理をつなぐ共通契約を検証します。</summary>
public sealed class AuthenticatedOperationsTests
{
    /// <summary>通常は指定したトークンから本人を確認できる検証器です。</summary>
    readonly GoogleIdTokenVerifier verifier = CreateVerifier("valid-token", "verified-user");
    /// <summary>有効なトークンが示す本人を操作の作成元に渡し、その結果を返すことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人を確認できた場合はその利用者に対応する操作が返されます()
    {
        (await AuthenticatedOperations.ForTokenAsync("valid-token", verifier, user => "操作: " + user.Id)).Should().Be("操作: verified-user");
    }

    /// <summary>本人を確認できないトークンに対して、操作の生成を行わず null を返すことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人を確認できない場合は操作を生成せずnullが返されます()
    {
        (await AuthenticatedOperations.ForTokenAsync<object>(
                "invalid-token", verifier, 操作の生成は行われない)).Should().BeNull();
    }

    /// <summary>検証器の障害を認証失敗に置き換えず、本人用の操作も生成しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 検証器で障害が発生したときは操作を生成せず元の例外が伝わります()
    {
        var failure = new InvalidOperationException("verification failure");
        var brokenVerifier = ArrangeFor検証器で障害が発生したときは操作を生成せず元の例外が伝わります(failure);

        var action = () => AuthenticatedOperations.ForTokenAsync<object>("valid-token", brokenVerifier, 操作の生成は行われない);

        (await action.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(failure);
    }

    /// <summary>本人の検証が障害で失敗する検証器を準備します。</summary>
    /// <param name="failure">本人確認の障害として返す例外。</param>
    /// <returns>指定した例外で本人確認に失敗する検証器。</returns>
    static GoogleIdTokenVerifier ArrangeFor検証器で障害が発生したときは操作を生成せず元の例外が伝わります(Exception failure) =>
        new(_ => Task.FromException<JsonWebToken.Payload>(failure), new FakeTimeProvider());

    /// <summary>認証の成功後に操作を生成する側の障害が発生したときも、元の例外が伝わることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人用の操作を生成するときに障害が発生した場合は元の例外が伝わります()
    {
        var failure = new InvalidOperationException("operation failure");

        var action = () => AuthenticatedOperations.ForTokenAsync<object>("valid-token", verifier, _ => throw failure);

        (await action.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(failure);
    }

    /// <summary>認証が成功しないケースで操作の作成が呼ばれた場合、テストを失敗させます。</summary>
    /// <param name="_">操作の作成に渡される利用者。このテストでは操作の作成自体を許さないため使用しません。</param>
    /// <returns>例外により結果は返りません。</returns>
    /// <exception cref="InvalidOperationException">操作を作成してはいけない経路から呼ばれた場合。</exception>
    static object 操作の生成は行われない(User _) => throw new InvalidOperationException("Unexpected operation creation");
}
