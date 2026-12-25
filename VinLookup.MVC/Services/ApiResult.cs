using System.Diagnostics.CodeAnalysis;

namespace VinLookup.MVC.Services;

/// <summary>Either a value or an error message that can be shown to the user.</summary>
public class ApiResult<T> where T : class
{
    public T? Value { get; private init; }
    public string? Error { get; private init; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Value is not null;

    public static ApiResult<T> Ok(T value) => new() { Value = value };
    public static ApiResult<T> Fail(string error) => new() { Error = error };
}
