using System.Text.Json.Serialization;

namespace Voyara.SharedKernel.Results;

/// <summary>
/// Result of an operation that produces a value and can fail with an expected business error.
/// </summary>
[JsonConverter(typeof(ResultJsonConverterFactory))]
public sealed class Result<TValue> : Result
{
    private readonly TValue? _value;

    internal Result(TValue? value, bool isSuccess, Error error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    /// <summary>The produced value; only meaningful when the result succeeded.</summary>
    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("The value of a failed result cannot be accessed.");

    public static implicit operator Result<TValue>(TValue value) => Success(value);
}
