using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Common;

namespace Api.Controllers
{
    /// <summary>
    /// API endpoints for game transactions and purchase receipts
    /// Used by MarketplaceService for ProcessReceipt callback
    /// </summary>
    [ApiController]
    [Route("gametransactions")]
    public class GameTransactionsController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public GameTransactionsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// GET /gametransactions/getpendingtransactions?PlaceId={placeId}&PlayerId={playerId}
        /// Returns pending purchase receipts for a player
        /// Called by MarketplaceService when player joins or after purchase
        /// </summary>
        [HttpGet("getpendingtransactions")]
        public IActionResult GetPendingTransactions([FromQuery] long PlaceId, [FromQuery] long PlayerId)
        {
            // This endpoint currently has no persistent transaction store. Do not
            // report an empty successful result as if pending receipts were checked.
            return StatusCode(503, new { error = "Game transaction storage is not configured" });
        }

        /// <summary>
        /// POST /gametransactions/settransactionstatuscomplete
        /// Marks a transaction receipt as processed/completed
        /// Called by MarketplaceService after ProcessReceipt callback returns PurchaseGranted
        /// </summary>
        [HttpPost("settransactionstatuscomplete")]
        [Consumes("application/x-www-form-urlencoded", "multipart/form-data", "application/json")]
        public IActionResult SetTransactionStatusComplete()
        {
            return StatusCode(503, new { success = false, error = "Game transaction persistence is not implemented" });
        }

        /// <summary>
        /// POST /gametransactions/createtransaction
        /// Creates a new game transaction record (for testing/internal use)
        /// </summary>
        [HttpPost("createtransaction")]
        public IActionResult CreateTransaction(
            [FromForm] long playerId,
            [FromForm] long placeId,
            [FromForm] long productId,
            [FromForm] int priceInRobux,
            [FromForm] int priceInTix)
        {
            return StatusCode(503, new { success = false, error = "Game transaction persistence is not implemented" });
        }

        /// <summary>
        /// GET /gametransactions/hastransaction?receipt={receipt}
        /// Check if a transaction exists and its status
        /// </summary>
        [HttpGet("hastransaction")]
        public IActionResult HasTransaction([FromQuery] string receipt)
        {
            return StatusCode(503, new { exists = false, error = "Game transaction persistence is not implemented" });
        }

    }
}
