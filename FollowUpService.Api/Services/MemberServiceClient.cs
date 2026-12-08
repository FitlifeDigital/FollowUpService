using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace FollowUpService.Api.Services;

public record MemberInfo(Guid Id, string Name, Guid TrainerId, bool HasConsent);

public interface IMemberServiceClient
{
    Task<MemberInfo?> GetMemberAsync(Guid memberId, CancellationToken ct = default);
}

public class MemberServiceClient(HttpClient httpClient, IConfiguration configuration) : IMemberServiceClient
{
    public async Task<MemberInfo?> GetMemberAsync(Guid memberId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/members/{memberId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateServiceToken());

        var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MemberInfo>(cancellationToken: ct);
    }

    private string CreateServiceToken()
    {
        var jwtSection = configuration.GetSection("Jwt");
        var key = jwtSection["Key"]
            ?? throw new InvalidOperationException("Jwt:Key mangler i konfigurationen.");

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSection["Issuer"],
            audience: jwtSection["Audience"],
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, "followup-service"),
                new Claim("role", "service")
            ],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}