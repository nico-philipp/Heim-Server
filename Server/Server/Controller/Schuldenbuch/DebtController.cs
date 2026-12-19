using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schuldenbuch.Core.DTOs.DebtDtos;
using Schuldenbuch.Core.Extensions;
using Schuldenbuch.Core.Interfaces;

namespace Server.Controller.Schuldenbuch
{
    [Authorize]
    [ApiController]
    [Route("api/Schuldenbuch/[controller]")]
    public class DebtController : ControllerBase
    {
        private readonly IDebtService _debtService;

        public DebtController(IDebtService debtService)
        {
            _debtService = debtService;
        }

        [HttpPost]
        public async Task<IActionResult> AddDebt([FromBody] AddDebtDto dto)
        {
            try
            {
                var userId = User.GetUserId();
                var result = await _debtService.AddDebtAsync(dto, userId);

                return result.Status switch
                {
                    DebtStatus.Success => Ok(result),
                    DebtStatus.ValidationError => BadRequest(result),
                    DebtStatus.IdNotFound => NotFound(result),
                    _ => StatusCode(500, "Unexpected error occurred.")
                };
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Fehler in AddDebt: {ex.Message}\n{ex.StackTrace}");
                return StatusCode(500, "Ein interner Fehler ist aufgetreten. Bitte versuchen Sie es später erneut.");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDebt(int id)
        {
            var userId = User.GetUserId();
            var result = await _debtService.DeleteDebtAsync(id, userId);

            return result.Status switch
            {
                DeleteStatus.Success => Ok(result),
                DeleteStatus.NotFound => NotFound(result),
                _ => StatusCode(500, "Unexpected error occurred.")
            };
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDebt(int id, [FromBody] UpdateDebtRequestDto request)
        {
            var userId = User.GetUserId();
            var result = await _debtService.UpdateDebtAsync(id, request.Amount, userId);

            return result.Status switch
            {
                UpdateStatus.Success => Ok(result),
                UpdateStatus.Failed => NotFound(result),
                UpdateStatus.ValidationError => BadRequest(result),
                _ => StatusCode(500, "Unexpected error occurred.")
            };
        }
    }
}
