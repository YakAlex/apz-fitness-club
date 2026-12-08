using FitnessClub.Application.Membership;
using Microsoft.AspNetCore.Mvc;

namespace FitnessClub.WebApi.Controllers;

// Контролер приймає команду і повертає DTO
[ApiController]
[Route("api/members")]
public sealed class MembersController(IMemberService members) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<MemberListItemDto>> GetAll(CancellationToken ct) => members.List(ct);

    [HttpGet("{id:guid}")]
    public Task<MemberDetailsDto> GetById(Guid id, CancellationToken ct) => members.Get(id, ct);

    [HttpPost]
    public async Task<ActionResult<MemberDetailsDto>> Register(RegisterMemberCommand command, CancellationToken ct)
    {
        var member = await members.Register(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    [HttpPost("{id:guid}/subscriptions")]
    public Task<MemberDetailsDto> BuySubscription(Guid id, BuySubscriptionCommand command, CancellationToken ct) =>
        members.BuySubscription(id, command, ct);
}
