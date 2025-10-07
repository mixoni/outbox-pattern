
namespace OutboxPattern.Api.Domain;

public interface IHasDomainEvents
{
    List<object> DomainEvents { get; }
    void ClearDomainEvents();
}
