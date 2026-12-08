using FitnessClub.Application.Training;
using FitnessClub.WebApi.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace FitnessClub.WebApi.Controllers;

[ApiController]
[Route("api/classes")]
public sealed class ClassesController(IClassService classes) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ClassDto>> GetAll(CancellationToken ct) => classes.List(ct);

    [HttpGet("{id:guid}")]
    public Task<ClassDto> GetById(Guid id, CancellationToken ct) => classes.Get(id, ct);

    [HttpPost]
    public async Task<ActionResult<ClassDto>> Schedule(ScheduleClassRequest request, CancellationToken ct)
    {
        var created = await classes.Schedule(request.Title, request.Coach, request.StartsAt,
            request.DurationMinutes, request.Capacity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/bookings")]
    public Task<ClassDto> Book(Guid id, BookClassRequest request, CancellationToken ct) =>
        classes.Book(id, request.MemberId, ct);

    [HttpDelete("{id:guid}/bookings/{memberId:guid}")]
    public Task<ClassDto> CancelBooking(Guid id, Guid memberId, CancellationToken ct) =>
        classes.CancelBooking(id, memberId, ct);
}
