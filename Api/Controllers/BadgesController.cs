using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using Assets;

namespace Api.Controllers
{
    [ApiController]
    [Route("badges")]
    public class BadgesController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AssetsRepository _assetsRepo = new AssetsRepository();
        private readonly UserAssetsRepository _userAssetsRepo = new UserAssetsRepository();

        public BadgesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpPost("award")]
        public async Task<IActionResult> AwardBadge([FromQuery] long badgeId, [FromQuery] long userId)
        {
            // This write endpoint is for trusted game servers, not arbitrary clients.
            // Configure InternalApi:BadgeAwardKey as a deployment secret.
            var configuredKey = _configuration["InternalApi:BadgeAwardKey"];
            var suppliedKey = Request.Headers["X-Game-Server-Key"].ToString();
            if (string.IsNullOrWhiteSpace(configuredKey))
                return StatusCode(503, new { error = "Badge awarding is not configured for trusted game servers" });

            var expectedBytes = Encoding.UTF8.GetBytes(configuredKey);
            var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey);
            if (suppliedBytes.Length != expectedBytes.Length ||
                !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
                return Unauthorized();

            if (badgeId <= 0 || userId <= 0)
                return Content("0", "text/plain");

            try
            {
                var connStr = _configuration.GetConnectionString("Default");
                if (string.IsNullOrWhiteSpace(connStr))
                    return Content("0", "text/plain");

                var exists = await _assetsRepo.BadgeExistsAsync(connStr, badgeId);
                if (!exists)
                    return Content("0", "text/plain");

                await _userAssetsRepo.AddUserAssetAsync(connStr, userId, badgeId);

                await _assetsRepo.IncrementAssetSalesAsync(connStr, badgeId);

                return Content("Success", "text/plain");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] AwardBadge: {ex.Message}");
                return Content("0", "text/plain");
            }
        }

        [HttpGet("has-badge")]
        public async Task<IActionResult> HasBadge([FromQuery] long userId, [FromQuery] long badgeId)
        {
            if (userId <= 0 || badgeId <= 0)
                return Content("Failure", "text/plain");

            try
            {
                var connStr = _configuration.GetConnectionString("Default");
                if (string.IsNullOrWhiteSpace(connStr))
                    return Content("Failure", "text/plain");

                var owns = await _userAssetsRepo.UserOwnsAssetAsync(connStr, userId, badgeId);
                return Content(owns ? "Success" : "Failure", "text/plain");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] HasBadge: {ex.Message}");
                return Content("Failure", "text/plain");
            }
        }

        [HttpGet("is-disabled")]
        public IActionResult IsDisabled([FromQuery] long badgeId, [FromQuery] long placeId)
        {
            if (badgeId <= 0)
                return Content("0", "text/plain");

            return Content("0", "text/plain");
        }

        [HttpGet("is-legal")]
        public async Task<IActionResult> IsLegal([FromQuery] long badgeId, [FromQuery] long placeId)
        {
            if (badgeId <= 0)
                return Content("0", "text/plain");

            try
            {
                var connStr = _configuration.GetConnectionString("Default");
                if (string.IsNullOrWhiteSpace(connStr))
                    return Content("0", "text/plain");

                var exists = await _assetsRepo.BadgeExistsAsync(connStr, badgeId);
                return Content(exists ? "1" : "0", "text/plain");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] IsLegal: {ex.Message}");
                return Content("0", "text/plain");
            }
        }

        [HttpPost("enable")]
        public IActionResult EnableBadge([FromQuery] long badgeId)
        {
            if (badgeId <= 0)
                return BadRequest(new { success = false, error = "Invalid badge ID" });

            return StatusCode(503, new { success = false, error = "Badge state management is not implemented" });
        }

        [HttpPost("disable")]
        public IActionResult DisableBadge([FromQuery] long badgeId)
        {
            if (badgeId <= 0)
                return BadRequest(new { success = false, error = "Invalid badge ID" });

            return StatusCode(503, new { success = false, error = "Badge state management is not implemented" });
        }
    }
}
