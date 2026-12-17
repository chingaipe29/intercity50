namespace LusakaBusTerminus.Domain.Common;

/// <summary>
/// Thrown when a business rule is broken. The API layer can map this to a 400/409 response in middleware.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
