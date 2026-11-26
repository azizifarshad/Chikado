using Chikado.Application.Auth.Contracts;
using Chikado.Domain.Entities;

namespace Chikado.Application.Auth.Interfaces;

public interface IJwtTokenService
{
    SessionTokens GenerateTokens(User user);
    string HashRefreshToken(string refreshToken);
}
