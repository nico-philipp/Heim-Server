using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Schuldenbuch.Core.DTOs.ExpenseDtos;
using Schuldenbuch.Core.Extensions;
using Schuldenbuch.Core.Interfaces;

namespace Server.Controller.Haushalt
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ExpenseController : ControllerBase
    {
        private readonly IExpenseService _expenses;

        public ExpenseController(IExpenseService expenses)
        {
            _expenses = expenses;
        }

        [HttpGet]
        public async Task<IActionResult> GetMonth([FromQuery] int year, [FromQuery] int month)
        {
            if (year < 2000 || year > 2100 || month < 1 || month > 12)
                return BadRequest(new { message = "Ungültiger Monat." });

            var list = await _expenses.GetMonthAsync(User.GetUserId(), year, month);
            return Ok(list);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary([FromQuery] int year)
        {
            if (year < 2000 || year > 2100)
                return BadRequest(new { message = "Ungültiges Jahr." });

            var summary = await _expenses.GetYearSummaryAsync(User.GetUserId(), year);
            return Ok(summary);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ExpenseRequest request)
        {
            var error = Validate(request);
            if (error != null)
                return BadRequest(new { message = error });

            var entry = await _expenses.AddAsync(User.GetUserId(), request);
            return Ok(entry);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _expenses.DeleteAsync(User.GetUserId(), id);
            if (!deleted)
                return NotFound(new { message = "Eintrag nicht gefunden." });

            return NoContent();
        }

        private static string? Validate(ExpenseRequest r)
        {
            if (r.Amount <= 0) return "Der Betrag muss größer als 0 sein.";
            if (r.Amount > 1_000_000) return "Der Betrag ist zu hoch.";
            if (r.Date > DateOnly.FromDateTime(DateTime.Today.AddDays(1)))
                return "Das Datum darf nicht in der Zukunft liegen.";
            if (r.Note?.Length > 200) return "Die Notiz darf höchstens 200 Zeichen lang sein.";
            return null;
        }
    }
}