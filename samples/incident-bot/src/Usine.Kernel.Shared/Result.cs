namespace Usine.Kernel.Shared;

/// <summary>Clé de traduction d'une erreur métier (i18n), comme dans WOW.</summary>
public readonly record struct TranslationKey(string Value)
{
    public override string ToString() => Value;
}

public sealed class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public TranslationKey? ErrorKey { get; }

    private Result(bool isSuccess, TranslationKey? errorKey)
    {
        IsSuccess = isSuccess;
        ErrorKey = errorKey;
    }

    public static Result Success() => new(true, null);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result Failure(TranslationKey errorKey) => new(false, errorKey);
    public static Result<T> Failure<T>(TranslationKey errorKey) => Result<T>.Failure(errorKey);
}

public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; }
    public TranslationKey? ErrorKey { get; }

    private Result(bool isSuccess, T? value, TranslationKey? errorKey)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorKey = errorKey;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(TranslationKey errorKey) => new(false, default, errorKey);
}
