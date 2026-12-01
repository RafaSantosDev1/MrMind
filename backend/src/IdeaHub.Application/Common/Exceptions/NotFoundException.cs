namespace IdeaHub.Application.Common.Exceptions;

/// <summary>
/// Exception thrown when a requested resource cannot be found.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }
}
