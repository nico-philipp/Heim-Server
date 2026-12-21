using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schuldenbuch.Core.DTOs.FinanceDtos;
using Schuldenbuch.Core.Extensions;
using Schuldenbuch.Core.Interfaces;

namespace Server.Controller.Finanzen
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FinanceController : ControllerBase
    {
        private readonly IFinanceService _financeService;

        public FinanceController(IFinanceService financeService)
        {
            _financeService = financeService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var userId = User.GetUserId();
            var entries = await _financeService.GetAllAsync(userId);
            return Ok(entries);
        }

        [HttpPost]
        public async Task<IActionResult> Add([FromBody] AddFinanceEntryDto dto)
        {
            var userId = User.GetUserId();
            var result = await _financeService.AddAsync(dto, userId);

            return result.Status switch
            {
                FinanceStatus.Success => Ok(result),
                FinanceStatus.ValidationError => BadRequest(result),
                _ => StatusCode(500, "Unexpected error occurred.")
            };
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.GetUserId();
            var result = await _financeService.DeleteAsync(id, userId);

            return result.Status switch
            {
                FinanceStatus.Success => Ok(result),
                FinanceStatus.NotFound => NotFound(result),
                _ => StatusCode(500, "Unexpected error occurred.")
            };
        }
    }
}