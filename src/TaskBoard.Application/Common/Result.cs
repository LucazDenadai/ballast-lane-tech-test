namespace TaskBoard.Application.Common;

/// <summary>A business failure a use case reports instead of throwing (ADR-0002); the API maps each kind to HTTP.</summary>
public abstract record Error(string Message);

/// <summary>Invalid input: every invalid field with all its messages, keyed by the request field name.</summary>
public sealed record ValidationError(IReadOnlyDictionary<string, string[]> Fields)
    : Error("One or more fields are invalid.");

/// <summary>The request clashes with existing data, e.g. an email already registered.</summary>
public sealed record ConflictError(string Message) : Error(Message);

/// <summary>The resource does not exist, or belongs to someone else and must not be revealed.</summary>
public sealed record NotFoundError(string Message) : Error(Message);

/// <summary>The caller could not be authenticated, e.g. wrong credentials.</summary>
public sealed record UnauthorizedError(string Message) : Error(Message);

/// <summary>The outcome of a use case: a value on success, an <see cref="Error"/> otherwise.</summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T? value, Error? error)
    {
        _value = value;
        Error = error;
    }

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("A failed result has no value.");

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => Failure(error);

    private static Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(default, error);
    }
}
