using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Training;

// Запис учасника на заняття. Частина агрегату GroupClass.
// Учасник тут — лише MemberId: профіль належить контексту Membership.
public sealed class Booking : Entity
{
    public Guid MemberId { get; private set; }
    public DateTime BookedAt { get; private set; }

    private Booking() { } // для EF Core

    internal Booking(Guid memberId, DateTime bookedAt)
    {
        MemberId = memberId;
        BookedAt = bookedAt;
    }
}
