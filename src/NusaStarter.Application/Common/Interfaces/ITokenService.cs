using NusaStarter.Domain.Identity;

namespace NusaStarter.Application.Common.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(AppUser user, IEnumerable<string> roles, IEnumerable<string> permissions);
    RefreshToken GenerateRefreshToken(Guid userId);
}
