using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Interfaces;

public interface ITokenService
{
    int RefreshTokenDays { get; }
    string CreateAccessToken(User user);
    string CreateRefreshToken();
}
