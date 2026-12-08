using FollowUpService.Api.Models;
using FollowUpService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FollowUpService.Api.Controllers;

[ApiController]
[Route("api/followups")]
public class FollowUpController(IMemberServiceClient memberServiceClient) : ControllerBase
{
    // Midlertidig in-memory liste, så vi kan teste uden database
    private static readonly List<FollowUpCase> Cases = new();

    // 1. Modtager besked om inaktivt medlem og slår træner + samtykke op i MemberService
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

        Cases.Add(newCase);
        return CreatedAtAction(nameof(GetForTrainer), new { trainerId = newCase.TrainerId }, newCase);
    }

    // 2. Trænerens liste: "Trænger til et skub"
    [HttpGet("trainer/{trainerId:guid}")]
    public IActionResult GetForTrainer(Guid trainerId)
    {
        var pendingCases = Cases
            .Where(c => c.TrainerId == trainerId && c.Status == "Pending")
            .ToList();

        return Ok(pendingCases);
    }

    // 3. Træneren sender et skub til medlemmet
    [HttpPost("{id:guid}/nudge")]
    public IActionResult SendNudge(Guid id, [FromBody] NudgeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("Nudge message cannot be empty.");

        var followUp = Cases.FirstOrDefault(c => c.Id == id);
        if (followUp is null)
            return NotFound("Opfølgningssag ikke fundet.");

        followUp.NudgeMessage = request.Message;
        followUp.Status = "NudgeSent";

        return Ok(followUp);
    }

    // 4. Medlemmet henter sine beskeder i appen
    [HttpGet("member/{memberId:guid}")]
    public IActionResult GetForMember(Guid memberId)
    {
        var memberNudges = Cases
            .Where(c => c.MemberId == memberId && c.Status == "NudgeSent")
            .ToList();

        return Ok(memberNudges);
    }
}

public record InactiveMemberRequest(Guid MemberId, int InactiveDays);
public record NudgeRequest(string Message);