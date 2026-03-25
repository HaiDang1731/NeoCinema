namespace NeoCinema.Core.Models
{
    public class Result
    {
        public bool IsSuccess { get; private set; }
        public string? ErrorMessage { get; private set; }

        public static Result Success() => new Result { IsSuccess = true };
        public static Result Failure(string message) => new Result { IsSuccess = false, ErrorMessage = message };
        public static Result NotFound() => Failure("Not found");
    }
}


