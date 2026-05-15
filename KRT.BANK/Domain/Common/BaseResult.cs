namespace KRT.BANK.Domain.Common
{
    public class Result<T>
    {
        public bool IsSuccess { get; }
        public bool IsFailure => !IsSuccess;
        public T? Value { get; }
        public Error? Error { get; }

        private Result(T value)
        {
            IsSuccess = true;
            Value = value;
            Error = null;
        }

        private Result(Error error)
        {
            IsSuccess = false;
            Value = default;
            Error = error;
        }

        public static Result<T> Success(T value) => new(value);
        public static Result<T> Failure(Error error) => new(error);

        public static implicit operator Result<T>(T value) => Success(value);
        public static implicit operator Result<T>(Error error) => Failure(error);
    }

    public class Error
    {
        public string Code { get; }
        public string Message { get; }
        public ErrorType Type { get; }

        public Error(string code, string message, ErrorType type = ErrorType.Business)
        {
            Code = code;
            Message = message;
            Type = type;
        }

        public static Error NotFound(string code, string message)
            => new(code, message, ErrorType.NotFound);

        public static Error Validation(string code, string message)
            => new(code, message, ErrorType.Validation);

        public static Error Conflict(string code, string message)
            => new(code, message, ErrorType.Conflict);

        public static Error Unauthorized(string code, string message)
            => new(code, message, ErrorType.Unauthorized);

        public static Error Business(string code, string message)
            => new(code, message, ErrorType.Business);
    }

    public enum ErrorType
    {
        NotFound,
        Validation,
        Conflict,
        Unauthorized,
        Business,
        Infrastructure
    }
}
