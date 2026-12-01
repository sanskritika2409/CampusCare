namespace CampusCare.Helpers;

// throw this anywhere in the services, the middleware turns it into a clean JSON error
public class AppException : Exception
{
    public int StatusCode { get; }

    public AppException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
