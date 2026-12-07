using FollowUpService.Api.Controllers;
using FollowUpService.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace FollowUpService.Tests;

public class FollowUpControllerTests
{
    [Fact]
    public void RegisterInactive_CreatesPendingCase_AndShowsOnTrainerList()
    {
        // Arrange
        var controller = new FollowUpController();
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();
        var request = new InactiveMemberRequest(memberId, trainerId, 14);

        // Act
        var createResult = controller.RegisterInactive(request);
        var listResult = controller.GetForTrainer(trainerId);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(createResult);
        var createdCase = Assert.IsType<FollowUpCase>(created.Value);
        Assert.Equal("Pending", createdCase.Status);

        var okList = Assert.IsType<OkObjectResult>(listResult);
        var cases = Assert.IsType<List<FollowUpCase>>(okList.Value);
        Assert.Single(cases);
    }

    [Fact]
    public void SendNudge_UpdatesStatus_AndDeliversMessageToMember()
    {
        // Arrange
        var controller = new FollowUpController();
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();

        var created = (CreatedAtActionResult)controller.RegisterInactive(
            new InactiveMemberRequest(memberId, trainerId, 10));
        var followUpCase = (FollowUpCase)created.Value!;

        // Act
        var nudgeResult = controller.SendNudge(followUpCase.Id, new NudgeRequest("Kom ned og træn!"));
        var memberResult = controller.GetForMember(memberId);

        // Assert
        var okNudge = Assert.IsType<OkObjectResult>(nudgeResult);
        var updatedCase = Assert.IsType<FollowUpCase>(okNudge.Value);
        Assert.Equal("NudgeSent", updatedCase.Status);
        Assert.Equal("Kom ned og træn!", updatedCase.NudgeMessage);

        var okMember = Assert.IsType<OkObjectResult>(memberResult);
        var memberMessages = Assert.IsType<List<FollowUpCase>>(okMember.Value);
        Assert.Single(memberMessages);
    }

    [Fact]
    public void SendNudge_ReturnsNotFound_WhenIdDoesNotExist()
    {
        // Arrange
        var controller = new FollowUpController();

        // Act
        var result = controller.SendNudge(Guid.NewGuid(), new NudgeRequest("Hej!"));

        // Assert
        Assert.IsType<NotFoundObjectResult>(result);
    }
    
    [Fact]
    public void SendNudge_ReturnsBadRequest_WhenMessageIsEmpty()
    {
        // Arrange
        var controller = new FollowUpController();
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();
        var created = (CreatedAtActionResult)controller.RegisterInactive(
            new InactiveMemberRequest(memberId, trainerId, 14));
        var followUpCase = (FollowUpCase)created.Value!;

        // Act
        var result = controller.SendNudge(followUpCase.Id, new NudgeRequest("   "));

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }
}