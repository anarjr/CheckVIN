namespace VinLookup.API.Common;

public enum ServiceStatus { Ok, Invalid, NotFound, Unavailable }

/// <summary>Expected outcomes of a service call; the controller maps the status to an HTTP code.</summary>
public record ServiceResult<T>(ServiceStatus Status, T? Value, string? Error) where T : class
{
    public static ServiceResult<T> Ok(T value) => new(ServiceStatus.Ok, value, null);
    public static ServiceResult<T> Fail(ServiceStatus status, string error) => new(status, null, error);
}
