using FollowUpService.Api.Models;

namespace FollowUpService.Api.Services;

public interface IFollowUpStore
{
    void Add(FollowUpCase followUpCase);
    List<FollowUpCase> GetPendingForTrainer(Guid trainerId);
    FollowUpCase? GetById(Guid id);
    List<FollowUpCase> GetNudgesForMember(Guid memberId);
}

public class InMemoryFollowUpStore : IFollowUpStore
{
    private readonly List<FollowUpCase> _cases = new();

    public void Add(FollowUpCase followUpCase) => _cases.Add(followUpCase);

    public List<FollowUpCase> GetPendingForTrainer(Guid trainerId) =>
        _cases.Where(c => c.TrainerId == trainerId && c.Status == "Pending").ToList();

    public FollowUpCase? GetById(Guid id) =>
        _cases.FirstOrDefault(c => c.Id == id);

    public List<FollowUpCase> GetNudgesForMember(Guid memberId) =>
        _cases.Where(c => c.MemberId == memberId && c.Status == "NudgeSent").ToList();
}