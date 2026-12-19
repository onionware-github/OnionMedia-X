using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YoutubeDLSharp.Metadata
{
    [JsonSourceGenerationOptions(
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = [typeof(LenientInt32Converter), typeof(LenientInt64Converter)])]
    [JsonSerializable(typeof(VideoData))]
    internal partial class YoutubeDLSharpJsonContext : JsonSerializerContext;

    // yt-dlp sometimes writes integral values as floating point numbers (e.g. 1920.0), which Newtonsoft accepted but not System.Text.Json.
    internal sealed class LenientInt32Converter : JsonConverter<int?>
    {
        public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            if (reader.TokenType == JsonTokenType.String && !double.TryParse(reader.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)) return null;
            return (int)Math.Round(reader.TokenType == JsonTokenType.String ? double.Parse(reader.GetString(), System.Globalization.CultureInfo.InvariantCulture) : reader.GetDouble());
        }

        public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteNumberValue(value.Value); else writer.WriteNullValue();
        }
    }

    internal sealed class LenientInt64Converter : JsonConverter<long?>
    {
        public override long? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            if (reader.TokenType == JsonTokenType.String && !double.TryParse(reader.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)) return null;
            return (long)Math.Round(reader.TokenType == JsonTokenType.String ? double.Parse(reader.GetString(), System.Globalization.CultureInfo.InvariantCulture) : reader.GetDouble());
        }

        public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteNumberValue(value.Value); else writer.WriteNullValue();
        }
    }
}
