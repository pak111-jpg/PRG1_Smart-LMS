namespace SchulApp.Services;

/// <summary>
/// Thrown by the service layer when an input violates a rule (e.g. empty name,
/// duplicate subject, title too long) or refers to an entry that no longer exists.
/// The UI shows the message as a hint - unlike technical errors, which are reported
/// as errors.
/// </summary>
public class ValidationException : Exception
{
    public ValidationException(string message) : base(message)
    {
    }
}
