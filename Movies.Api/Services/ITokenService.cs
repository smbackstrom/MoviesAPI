namespace Movies.Api.Services
{
    public interface ITokenService
    {
        string CreateToken(
            string userId,
            string username,
            DateTime expiresAt);
    }
}
