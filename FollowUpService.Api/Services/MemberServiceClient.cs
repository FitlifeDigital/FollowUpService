using System.Net;
using System.Net.Http.Json;

namespace FollowUpService.Api.Services;

public record MemberInfo(Guid Id, string Name, Guid TrainerId, bool HasConsent);

public interface IMemberServiceClient
{
    Task<MemberInfo?> GetMemberAsync(Guid memberId, CancellationToken ct = default);
}

public class MemberServiceClient(HttpClient httpClient) : IMemberServiceClient
{
    public async Task<MemberInfo?> GetMemberAsync(Guid memberId, CancellationToken ct = default)
    {
        var response = await httpClient.GetAsync($"api/members/{memberId}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MemberInfo>(cancellationToken: ct);
    }
}