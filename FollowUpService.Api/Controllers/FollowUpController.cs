using FollowUpService.Api.Models;
using FollowUpService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FollowUpService.Api.Controllers;

[ApiController]
[Route("api/followups")]
public class FollowUpController(IMemberServiceClient memberServiceClient, IFollowUpStore store) : ControllerBase
{
    [HttpPost("inactive")]
    public async Task<IActionResult> RegisterInactive([FromBody] InactiveMemberRequest request, CancellationToken ct)
    {
        var member = await memberServiceClient.GetMemberAsync(request.MemberId, ct);

        if (member is null)
            return NotFound("Medlemmet blev ikke fundet i MemberService.");

        if (!member.HasConsent)
            return BadRequest("Medlemmet har ikke givet samtykke til aktivitetsdeling.");

        var newCase = new FollowUpCase
        {
            MemberId = member.Id,
            TrainerId = member.TrainerId,
            InactiveDays = request.InactiveDays
        };

        store.Add(newCase);
        return CreatedAtAction(nameof(GetForTrainer), new { trainerId = newCase.TrainerId }, newCase);
    }

    [HttpGet("trainer/{trainerId:guid}")]
    public IActionResult GetForTrainer(Guid trainerId)
    {
        var pendingCases = store.GetPendingForTrainer(trainerId);
        return Ok(pendingCases);
    }

    [HttpPost("{id:guid}/nudge")]
    public IActionResult SendNudge(Guid id, [FromBody] NudgeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("Nudge message cannot be empty.");

        var followUp = store.GetById(id);
        if (followUp is null)
            return NotFound("Opfølgningssag ikke fundet.");

        followUp.NudgeMessage = request.Message;
        followUp.Status = "NudgeSent";

        return Ok(followUp);
    }

    [HttpGet("member/{memberId:guid}")]
    public IActionResult GetForMember(Guid memberId)
    {
        var memberNudges = store.GetNudgesForMember(memberId);
        return Ok(memberNudges);
    }
}

public record InactiveMemberRequest(Guid MemberId, int InactiveDays);
public record NudgeRequest(string Message);