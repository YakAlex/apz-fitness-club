namespace FitnessClub.Domain.Common;

// Базова сутність: ідентичність визначається Id, а не значеннями полів
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
