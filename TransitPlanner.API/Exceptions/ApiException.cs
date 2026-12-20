namespace TransitPlanner.API.Exceptions;

public class ApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;

    public static ApiException NotFound(string message) => new(404, message);
    public static ApiException Conflict(string message) => new(409, message);
    public static ApiException Invalid(string message) => new(400, message);
}
