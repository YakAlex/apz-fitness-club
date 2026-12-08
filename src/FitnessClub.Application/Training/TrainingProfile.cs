using AutoMapper;
using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Заняття і новий запис — джерело для BookingConfirmationDto
internal sealed record BookingResult(GroupClass Class, Booking Booking);

public sealed class TrainingProfile : Profile
{
    public TrainingProfile()
    {
        CreateMap<Booking, BookingDto>();

        // Кінець заняття = початок + тривалість
        CreateMap<GroupClass, ClassListItemDto>()
            .ForMember(d => d.EndsAt, o => o.MapFrom(c => c.StartsAt.AddMinutes(c.DurationMinutes)));

        CreateMap<GroupClass, ClassDetailsDto>()
            .ForMember(d => d.EndsAt, o => o.MapFrom(c => c.StartsAt.AddMinutes(c.DurationMinutes)))
            .ForMember(d => d.Bookings, o => o.MapFrom(c => c.Bookings.OrderBy(b => b.BookedAt)));

        // Сплющення: ClassTitle <- Class.Title тощо, за іменами
        CreateMap<BookingResult, BookingConfirmationDto>()
            .ForMember(d => d.MemberId, o => o.MapFrom(r => r.Booking.MemberId))
            .ForMember(d => d.BookedAt, o => o.MapFrom(r => r.Booking.BookedAt));
    }
}
