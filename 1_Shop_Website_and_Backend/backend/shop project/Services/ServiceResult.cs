namespace shop_project.Services
{
    /// <summary>Outcome of a service call: success, or an HTTP-style status plus a message.</summary>
    public class ServiceResult
    {
        public bool Success { get; init; }
        public int StatusCode { get; init; } = 200;
        public string? Error { get; init; }
        public List<string>? Details { get; init; }
        /// <summary>Machine-readable reason (e.g. CARD_REQUIRED) so the front end can react.</summary>
        public string? Code { get; init; }

        public static ServiceResult Fail(int status, string error, List<string>? details = null, string? code = null) =>
            new() { Success = false, StatusCode = status, Error = error, Details = details, Code = code };
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Value { get; init; }

        public static ServiceResult<T> Ok(T value) => new() { Success = true, Value = value };

        public new static ServiceResult<T> Fail(int status, string error, List<string>? details = null, string? code = null) =>
            new() { Success = false, StatusCode = status, Error = error, Details = details, Code = code };
    }
}
