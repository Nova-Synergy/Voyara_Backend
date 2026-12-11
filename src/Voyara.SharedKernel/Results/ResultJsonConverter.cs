using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Voyara.SharedKernel.Results;

internal sealed class ErrorJsonConverter : JsonConverter<Error>
{
    public override Error? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected object when deserializing Error.");
        }

        string? code = null;
        string? description = null;
        var type = ErrorType.Failure;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return Error.Create(code ?? string.Empty, description ?? string.Empty, type);
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }

            var propertyName = reader.GetString();
            reader.Read();

            if (string.Equals(propertyName, nameof(Error.Code), StringComparison.OrdinalIgnoreCase))
            {
                code = reader.GetString();
            }
            else if (string.Equals(propertyName, nameof(Error.Description), StringComparison.OrdinalIgnoreCase))
            {
                description = reader.GetString();
            }
            else if (string.Equals(propertyName, nameof(Error.Type), StringComparison.OrdinalIgnoreCase))
            {
                type = reader.TokenType == JsonTokenType.String && Enum.TryParse<ErrorType>(reader.GetString(), true, out var parsed)
                    ? parsed
                    : (ErrorType)reader.GetInt32();
            }
            else
            {
                reader.Skip();
            }
        }

        throw new JsonException("Incomplete Error JSON payload.");
    }

    public override void Write(Utf8JsonWriter writer, Error value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString(options.PropertyNamingPolicy?.ConvertName(nameof(Error.Code)) ?? nameof(Error.Code), value.Code);
        writer.WriteString(options.PropertyNamingPolicy?.ConvertName(nameof(Error.Description)) ?? nameof(Error.Description), value.Description);
        writer.WriteNumber(options.PropertyNamingPolicy?.ConvertName(nameof(Error.Type)) ?? nameof(Error.Type), (int)value.Type);
        writer.WriteEndObject();
    }
}

internal sealed class ResultJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert == typeof(Result)
           || (typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Result<>));

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        if (typeToConvert == typeof(Result))
        {
            return new NonGenericResultJsonConverter();
        }

        var valueType = typeToConvert.GetGenericArguments()[0];
        var converterType = typeof(GenericResultJsonConverter<>).MakeGenericType(valueType);
        return (JsonConverter)Activator.CreateInstance(
            converterType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            null,
            null)!;
    }

    private sealed class NonGenericResultJsonConverter : JsonConverter<Result>
    {
        public override Result? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("Expected object when deserializing Result.");
            }

            bool isSuccess = false;
            Error? error = null;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    return isSuccess
                        ? Result.Success()
                        : Result.Failure(error ?? Error.Failure("General.Unknown", "Unknown error."));
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    continue;
                }

                var propertyName = reader.GetString();
                reader.Read();

                if (string.Equals(propertyName, nameof(Result.IsSuccess), StringComparison.OrdinalIgnoreCase))
                {
                    isSuccess = reader.GetBoolean();
                }
                else if (string.Equals(propertyName, nameof(Result.Error), StringComparison.OrdinalIgnoreCase))
                {
                    error = JsonSerializer.Deserialize<Error>(ref reader, options);
                }
                else
                {
                    reader.Skip();
                }
            }

            throw new JsonException("Incomplete Result JSON payload.");
        }

        public override void Write(Utf8JsonWriter writer, Result value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteBoolean(options.PropertyNamingPolicy?.ConvertName(nameof(Result.IsSuccess)) ?? nameof(Result.IsSuccess), value.IsSuccess);
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName(nameof(Result.Error)) ?? nameof(Result.Error));
            JsonSerializer.Serialize(writer, value.Error, options);
            writer.WriteEndObject();
        }
    }

    private sealed class GenericResultJsonConverter<TValue> : JsonConverter<Result<TValue>>
    {
        public override Result<TValue>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("Expected object when deserializing Result<TValue>.");
            }

            bool isSuccess = false;
            TValue? value = default;
            Error? error = null;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    return isSuccess
                        ? Result.Success(value!)
                        : Result.Failure<TValue>(error ?? Error.Failure("General.Unknown", "Unknown error."));
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    continue;
                }

                var propertyName = reader.GetString();
                reader.Read();

                if (string.Equals(propertyName, nameof(Result.IsSuccess), StringComparison.OrdinalIgnoreCase))
                {
                    isSuccess = reader.GetBoolean();
                }
                else if (string.Equals(propertyName, nameof(Result<TValue>.Value), StringComparison.OrdinalIgnoreCase))
                {
                    value = JsonSerializer.Deserialize<TValue>(ref reader, options);
                }
                else if (string.Equals(propertyName, nameof(Result.Error), StringComparison.OrdinalIgnoreCase))
                {
                    error = JsonSerializer.Deserialize<Error>(ref reader, options);
                }
                else
                {
                    reader.Skip();
                }
            }

            throw new JsonException("Incomplete Result<TValue> JSON payload.");
        }

        public override void Write(Utf8JsonWriter writer, Result<TValue> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteBoolean(options.PropertyNamingPolicy?.ConvertName(nameof(Result.IsSuccess)) ?? nameof(Result.IsSuccess), value.IsSuccess);
            if (value.IsSuccess)
            {
                writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName(nameof(Result<TValue>.Value)) ?? nameof(Result<TValue>.Value));
                JsonSerializer.Serialize(writer, value.Value, options);
            }
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName(nameof(Result.Error)) ?? nameof(Result.Error));
            JsonSerializer.Serialize(writer, value.Error, options);
            writer.WriteEndObject();
        }
    }
}
