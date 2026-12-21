using System;

namespace CaramelContentFramework.Core.Results;

public readonly struct Result
{
    private Result(string? error)
    {
        Error = error;
    }

    public string? Error { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => Error is not null;

    public static Result Ok() => new(null);

    public static Result Fail(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("A failure needs a reason.", nameof(error));
        }

        return new Result(error);
    }
}

public readonly struct Result<T>
{
    private readonly T? value;

    private Result(T? value, string? error)
    {
        this.value = value;
        Error = error;
    }

    public string? Error { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => Error is not null;

    public T Value => IsSuccess ? value! : throw new InvalidOperationException($"Result has no value: {Error}");

    public static Result<T> Ok(T value) => new(value, null);

    public static Result<T> Fail(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("A failure needs a reason.", nameof(error));
        }

        return new Result<T>(default, error);
    }

    public Result<TOut> Map<TOut>(Func<T, TOut> map) =>
        IsSuccess ? Result<TOut>.Ok(map(Value)) : Result<TOut>.Fail(Error!);

    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> bind) =>
        IsSuccess ? bind(Value) : Result<TOut>.Fail(Error!);

    public Result AsResult() => IsSuccess ? Result.Ok() : Result.Fail(Error!);
}
