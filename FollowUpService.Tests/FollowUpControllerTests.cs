using FollowUpService.Api.Controllers;
using FollowUpService.Api.Models;
using FollowUpService.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FollowUpService.Tests;

[TestClass]
public class FollowUpControllerTests
{
    private class FakeMemberServiceClient(MemberInfo? memberToReturn) : IMemberServiceClient
    {
        public Task<MemberInfo?> GetMemberAsync(Guid memberId, CancellationToken ct = default)
            => Task.FromResult(memberToReturn);
    }

    [TestMethod]
    public async Task RegisterInactive_CreatesPendingCase_AndShowsOnTrainerList_WhenMemberHasConsent()
    {
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();
        var fakeClient = new FakeMemberServiceClient(new MemberInfo(memberId, "Theis", trainerId, HasConsent: true));
        var controller = new FollowUpController(fakeClient, new InMemoryFollowUpStore());

        var createResult = await controller.RegisterInactive(new InactiveMemberRequest(memberId, 14), CancellationToken.None);
        var listResult = controller.GetForTrainer(trainerId);

        Assert.IsInstanceOfType(createResult, typeof(CreatedAtActionResult));
        var created = (CreatedAtActionResult)createResult;
        Assert.IsInstanceOfType(created.Value, typeof(FollowUpCase));
        var createdCase = (FollowUpCase)created.Value!;
        Assert.AreEqual("Pending", createdCase.Status);
        Assert.AreEqual(trainerId, createdCase.TrainerId);

        Assert.IsInstanceOfType(listResult, typeof(OkObjectResult));
        var okList = (OkObjectResult)listResult;
        var cases = (List<FollowUpCase>)okList.Value!;
        Assert.AreEqual(1, cases.Count);
    }

    [TestMethod]
    public async Task RegisterInactive_ReturnsBadRequest_WhenMemberHasNoConsent()
    {
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();
        var fakeClient = new FakeMemberServiceClient(new MemberInfo(memberId, "Mikkel", trainerId, HasConsent: false));
        var controller = new FollowUpController(fakeClient, new InMemoryFollowUpStore());

        var result = await controller.RegisterInactive(new InactiveMemberRequest(memberId, 14), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));
    }

    [TestMethod]
    public async Task RegisterInactive_ReturnsNotFound_WhenMemberDoesNotExist()
    {
        var fakeClient = new FakeMemberServiceClient(null);
        var controller = new FollowUpController(fakeClient, new InMemoryFollowUpStore());

        var result = await controller.RegisterInactive(new InactiveMemberRequest(Guid.NewGuid(), 14), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    [TestMethod]
    public async Task SendNudge_UpdatesStatus_AndDeliversMessageToMember()
    {
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();
        var fakeClient = new FakeMemberServiceClient(new MemberInfo(memberId, "Theis", trainerId, HasConsent: true));
        var controller = new FollowUpController(fakeClient, new InMemoryFollowUpStore());

        var created = (CreatedAtActionResult)await controller.RegisterInactive(
            new InactiveMemberRequest(memberId, 10), CancellationToken.None);
        var followUpCase = (FollowUpCase)created.Value!;

        var nudgeResult = controller.SendNudge(followUpCase.Id, new NudgeRequest("Kom ned og træn!"));
        var memberResult = controller.GetForMember(memberId);

        Assert.IsInstanceOfType(nudgeResult, typeof(OkObjectResult));
        var updatedCase = (FollowUpCase)((OkObjectResult)nudgeResult).Value!;
        Assert.AreEqual("NudgeSent", updatedCase.Status);
        Assert.AreEqual("Kom ned og træn!", updatedCase.NudgeMessage);

        Assert.IsInstanceOfType(memberResult, typeof(OkObjectResult));
        var memberMessages = (List<FollowUpCase>)((OkObjectResult)memberResult).Value!;
        Assert.AreEqual(1, memberMessages.Count);
    }

    [TestMethod]
    public void SendNudge_ReturnsNotFound_WhenIdDoesNotExist()
    {
        var controller = new FollowUpController(new FakeMemberServiceClient(null), new InMemoryFollowUpStore());

        var result = controller.SendNudge(Guid.NewGuid(), new NudgeRequest("Hej!"));

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    [TestMethod]
    public async Task SendNudge_ReturnsBadRequest_WhenMessageIsEmpty()
    {
        var memberId = Guid.NewGuid();
        var trainerId = Guid.NewGuid();
        var fakeClient = new FakeMemberServiceClient(new MemberInfo(memberId, "Theis", trainerId, HasConsent: true));
        var controller = new FollowUpController(fakeClient, new InMemoryFollowUpStore());
        var created = (CreatedAtActionResult)await controller.RegisterInactive(
            new InactiveMemberRequest(memberId, 14), CancellationToken.None);
        var followUpCase = (FollowUpCase)created.Value!;

        var result = controller.SendNudge(followUpCase.Id, new NudgeRequest("   "));

        Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));
    }
}