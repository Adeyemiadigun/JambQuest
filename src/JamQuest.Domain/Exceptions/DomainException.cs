namespace JamQuest.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}

public class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityType, object id)
        : base($"{entityType} with ID {id} was not found.") { }
}

public class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string rule, string detail)
        : base($"Business rule violated: {rule}. {detail}") { }
}
