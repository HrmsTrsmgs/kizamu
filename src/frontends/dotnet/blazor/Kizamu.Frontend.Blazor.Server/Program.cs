var builder = WebApplication.CreateBuilder(args);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
var app = builder.Build();
// 発行後に追加・変更される設定は静的ファイルミドルウェアで配信します。
app.UseStaticFiles();
app.MapStaticAssets();
app.MapReverseProxy();
app.MapFallbackToFile("index.html");
app.Run();
