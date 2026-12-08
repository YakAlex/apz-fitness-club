using FitnessClub.Application.Training;
using Microsoft.AspNetCore.Mvc;

namespace FitnessClub.WebApi.Controllers;

[ApiController]
[Route("api/classes")]
public sealed class ClassesController(IClassService classes) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ClassListItemDto>> GetAll(CancellationToken ct) => classes.List(ct);

    [HttpGet("{id:guid}")]
    public Task<ClassDetailsDto> GetById(Guid id, CancellationToken ct) => classes.Get(id, ct);

    [HttpPost]
    public async Task<ActionResult<ClassDetailsDto>> Schedule(ScheduleClassCommand command, CancellationToken ct)
    {
        var created = await classes.Schedule(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/bookings")]
    public Task<BookingConfirmationDto> Book(Guid id, BookClassCommand command, CancellationToken ct) =>
        classes.Book(id, command, ct);

    [HttpDelete("{id:guid}/bookings/{memberId:guid}")]
    public Task<ClassDetailsDto> CancelBooking(Guid id, Guid memberId, CancellationToken ct) =>
        classes.CancelBooking(id, memberId, ct);
}
