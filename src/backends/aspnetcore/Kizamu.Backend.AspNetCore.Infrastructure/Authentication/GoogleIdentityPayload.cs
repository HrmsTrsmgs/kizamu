using Google.Apis.Auth;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

[JsonConverter(typeof(GoogleIdentityPayloadConverter))]
internal sealed class GoogleIdentityPayload : JsonWebSignature.Payload
{
    // JSONの数値を文字列に変換せず、元の型で本人識別子を判定します。
    [JsonProperty("sub", NullValueHandling = NullValueHandling.Include)]
    object? SubjectClaim
    {
        set => Subject = value is string { Length: > 0 } identifier ? identifier : null;
    }
}

sealed class GoogleIdentityPayloadConverter : CustomCreationConverter<GoogleIdentityPayload>
{
    public override GoogleIdentityPayload Create(Type objectType) => new();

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
