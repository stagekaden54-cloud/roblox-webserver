using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Users;
using System.Threading.Tasks;
using Api.Services;

namespace Api.Controllers
{
    [ApiController]
    [Route("my")]
    public class MyController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly BalancesRepository _balances = new BalancesRepository();
        private readonly CurrentUserService _currentUserService;

        public MyController(IConfiguration config, CurrentUserService currentUserService)
        {
            _config = config;
            _currentUserService = currentUserService;
        }

        [HttpGet("balance")]
        public async Task<IActionResult> GetBalance()
        {
            long userId = await _currentUserService.GetUserIdAsync();
            if (userId <= 0)
                return StatusCode(403);

            var connStr = _config.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connStr))
                return StatusCode(500);

            var ub = await _balances.GetUserBalanceAsync(connStr, userId);
            return Ok(new { robux = ub.Robux, tickets = ub.Tickets });
        }

        [HttpGet("currency/balance")]
        public async Task<IActionResult> GetCurrencyBalance()
        {
            long userId = await _currentUserService.GetUserIdAsync();
            if (userId <= 0)
                return StatusCode(403);

            var connStr = _config.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connStr))
                return StatusCode(500);

            var ub = await _balances.GetUserBalanceAsync(connStr, userId);
            return Ok(new { robux = ub.Robux, tickets = ub.Tickets });
        }

        [HttpGet("economy-status")]
        public IActionResult GetEconomyStatus()
        {
            return Ok(new { isMarketplaceEnabled = true });
        }

        [HttpGet("platform-currency-budget")]
        public async Task<IActionResult> GetPlatformCurrencyBudget()
        {
            long userId = await _currentUserService.GetUserIdAsync();
            if (userId <= 0)
                return StatusCode(403);

            return Ok(0);
        }
    }
}
