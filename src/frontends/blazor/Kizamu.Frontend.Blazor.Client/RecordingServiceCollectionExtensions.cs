using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client;

/// <summary>認証情報ごとの記録サービスを構成します。</summary>
public static class RecordingServiceCollectionExtensions
{
    extension(IServiceCollection self)
    {
        /// <summary>認証情報を使ってHTTPで作業記録を操作するサービスを生成するファクトリを登録します。</summary>
        public IServiceCollection AddTimeRecordGatewayFactory() =>
            self.AddScoped<Func<string, ITimeRecordGateway>>(
                provider =>
                {
                    var client = provider.GetRequiredService<HttpClient>();
                    return token => new TimeRecordApiClient(client, token);
                });

        /// <summary>認証情報を使ってプロジェクトを操作するサービスのファクトリを登録します。</summary>
        public IServiceCollection AddProjectGatewayFactory() =>
            self.AddScoped<Func<string, IProjectGateway>>(
                provider =>
                {
                    var client = provider.GetRequiredService<HttpClient>();
                    return token => new ProjectApiClient(client, token);
                });
    }
}
