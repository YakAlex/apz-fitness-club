using FitnessClub.Application.Membership;
using FitnessClub.WebApi.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace FitnessClub.WebApi.Controllers;

// Контролер лише приймає HTTP-запит і делегує сценарій Application
[ApiController]
[Route("api/members")]
public sealed class MembersController(IMemberService members) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<MemberDto>> GetAll(CancellationToken ct) => members.List(ct);

    [HttpGet("{id:guid}")]
    public Task<MemberDto> GetById(Guid id, CancellationToken ct) => members.Get(id, ct);

    [HttpPost]
    public async Task<ActionResult<MemberDto>> Register(RegisterMemberRequest request, CancellationToken ct)
    {
        var member = await members.Register(request.FullName, request.Email, ct);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    [HttpPost("{id:guid}/subscriptions")]
    public Task<MemberDto> BuySubscription(Guid id, BuySubscriptionRequest request, CancellationToken ct) =>
        members.BuySubscription(id, request.Plan, request.StartDate, ct);
}
