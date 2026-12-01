using Google.Apis.Auth;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

/// <summary>Google のトークンから、空でない JSON 文字列の sub だけを本人識別子として読み取ります。</summary>
[JsonConverter(typeof(GoogleIdentityPayloadConverter))]
internal sealed class GoogleIdentityPayload : JsonWebSignature.Payload
{
    /// <summary>トークンの sub を元の JSON 型で受け取り、数値や空文字列を識別子として採用しないようにします。</summary>
    [JsonProperty("sub", NullValueHandling = NullValueHandling.Include)]
    object? SubjectClaim
    {
        set => Subject = value is string { Length: > 0 } identifier ? identifier : null;
    }
}

/// <summary>日付のように見える sub も、元の文字列としてペイロードに渡すための変換器です。</summary>
sealed class GoogleIdentityPayloadConverter : CustomCreationConverter<GoogleIdentityPayload>
{
    /// <summary>sub の型を確認できるペイロードをデシリアライズ先に使用します。</summary>
    public override GoogleIdentityPayload Create(Type objectType) => new();

    /// <summary>このペイロードの読み取り中だけ日付への自動変換を止め、処理後に読み手の元の設定を復元します。</summary>
    public override object? ReadJson(
        JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        var dateParseHandling = reader.DateParseHandling;
        try
        {
            // 日付形式の文字列も、本人識別子として元の表記を保ちます。
            reader.DateParseHandling = DateParseHandling.None;
            return base.ReadJson(reader, objectType, existingValue, serializer);
        }
        finally
        {
            reader.DateParseHandling = dateParseHandling;
        }
    }
}
