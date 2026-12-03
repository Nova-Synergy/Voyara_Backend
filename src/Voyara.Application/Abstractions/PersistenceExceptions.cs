namespace Voyara.Application.Abstractions;

/// <summary>
/// Thrown by <see cref="IUnitOfWork.SaveChangesAsync"/> when a row changed (or vanished) since it was loaded,
/// i.e. another request won an optimistic-concurrency race.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ConcurrencyConflictException(Exception? innerException = null)
        : base("The data was modified by another request.", innerException)
    {
    }
}

/// <summary>
/// Thrown by <see cref="IUnitOfWork.SaveChangesAsync"/> when the database rejects a write because it
/// violates a unique constraint or index, without exposing provider-specific exception types.
/// </summary>
public sealed class UniqueConstraintViolationException : Exception
{
    /// <summary>Name of the violated constraint or index, when the provider reports it.</summary>
    public string? ConstraintName { get; }

    /// <summary>Creates the exception.</summary>
    public UniqueConstraintViolationException(string? constraintName, Exception? innerException = null)
        : base($"A unique constraint was violated{(constraintName is null ? "." : $": {constraintName}.")}", innerException)
    {
        ConstraintName = constraintName;
    }
}
