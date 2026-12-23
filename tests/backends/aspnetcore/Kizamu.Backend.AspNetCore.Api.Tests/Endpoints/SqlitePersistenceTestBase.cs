using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints;

/// <summary>ホストを作り直すテストに、ケースごとのSQLiteファイルと、それを指定したホスト構成を用意します。</summary>
public abstract class SqlitePersistenceTestBase : IDisposable
{
    /// <summary>テストケースごとの保存先です。ホストを作り直しても内容を保ち、ケースの終了時に削除します。</summary>
    readonly TemporarySqliteDatabaseFile database = new();

    /// <summary>テストケースごとの保存先と、それを指定したホスト構成を用意します。</summary>
    /// <param name="factory">保存先の指定を加える元のホスト構成です。</param>
    /// <param name="signingKey">認証済みの要求に使う署名鍵です。</param>
    protected SqlitePersistenceTestBase(
        WebApplicationFactory<Program> factory,
        AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    {
        HostConfiguration =
            factory.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Kizamu", database.ConnectionString));
        SigningKey = signingKey;
    }

    /// <summary>保存先を指定したホスト構成です。ケース内で起動する各ホストの元になり、ケースの終了時に破棄します。</summary>
    protected WebApplicationFactory<Program> HostConfiguration { get; }

    /// <summary>各ホストへの要求を認証する、テストクラス間で共有の署名鍵です。</summary>
    protected AuthenticatedEndpointTestBase.SigningKeyFixture SigningKey { get; }

    /// <summary>このケースのホスト構成を破棄してから、保存先を削除します。</summary>
    public void Dispose()
    {
        HostConfiguration.Dispose();
        database.Dispose();
        GC.SuppressFinalize(this);
    }
}
