using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Movies.Api.DTO;
using Movies.Api.Services;

namespace Movies.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _configuration;

        public AuthController(
            ITokenService tokenService,
            IConfiguration configuration)
        {
            _tokenService = tokenService;
            _configuration = configuration;
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<LoginResponse> Login(
            LoginRequest request)
        {
            string? demoUsername = _configuration["DemoUser:Username"];

            string? demoPassword = _configuration["DemoUser:Password"];

            if (request.Username != demoUsername ||
                request.Password != demoPassword)
            {
                return Unauthorized();
            }

            DateTime expiresAt = DateTime.UtcNow.AddMinutes(30);

            string token = _tokenService.CreateToken("1", request.Username, expiresAt);

            LoginResponse response = new LoginResponse
                {
                    AccessToken = token,
                    ExpiresAt = expiresAt
                };

            return Ok(response);
        }
    }
}
