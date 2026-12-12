using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client;

/// <summary>認証情報ごとの記録サービスを構成します。</summary>
public static class RecordingServiceCollectionExtensions
{
    /// <summary>認証した利用者のトークンで通信するゲートウェイの生成方法を、画面のサービス登録に追加します。</summary>
    /// <param name="self">利用者ごとのゲートウェイのファクトリーを登録するサービスコレクション。</param>
    extension(IServiceCollection self)
    {
        /// <summary>認証情報を使ってHTTPで作業記録を操作するサービスを生成するファクトリを登録します。</summary>
        /// <returns>記録用ファクトリーを登録したサービスコレクション。</returns>
        public IServiceCollection AddTimeRecordGatewayFactory() =>
            self.AddScoped<Func<string, ITimeRecordGateway>>(
                provider =>
                {
                    var client = provider.GetRequiredService<HttpClient>();
                    return token => new TimeRecordApiClient(client, token);
                });

        /// <summary>認証情報を使ってプロジェクトを操作するサービスのファクトリを登録します。</summary>
        /// <returns>プロジェクト用ファクトリーを登録したサービスコレクション。</returns>
        public IServiceCollection AddProjectGatewayFactory() =>
            self.AddScoped<Func<string, IProjectGateway>>(
                provider =>
                {
                    var client = provider.GetRequiredService<HttpClient>();
                    return token => new ProjectApiClient(client, token);
                });
    }
}
