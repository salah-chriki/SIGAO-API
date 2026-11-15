using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Attributes;
using sigao.api.Services;

namespace sigao.api.Controllers
{
    /// <summary>
    /// The working-day calendar (holidays) and the per-stage wait thresholds. Everyone signed in reads them (the screens
    /// say which unit and which threshold they apply); the functional administrator and the administrator change them.
    /// </summary>
    [ApiController]
    [Route("api/work-calendar")]
    [Authorize]
    public class WorkCalendarController(IWorkCalendarService calendar, IHolidayImpactService impact, IExternalHolidaySource external)
        : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Get() => Ok(await calendar.GetAsync());

        [HttpPost("holidays")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> AddHoliday(SaveHolidayRequest request)
        {
            try { return Ok(await impact.TrackAsync(() => calendar.AddHolidayAsync(request))); }
            catch (ArgumentException e) { return BadRequest(new { message = e.Message }); }
        }

        /// <summary>Confirm a holiday's date (or move it) with its source; returns the days changed and the dossiers moved.</summary>
        [HttpPut("holidays/{id}")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> ConfirmHoliday(string id, ConfirmHolidayRequest request)
        {
            try
            {
                var change = await impact.TrackAsync(() => calendar.ConfirmHolidayAsync(id, request));
                return change.Result == null ? NotFound() : Ok(change);
            }
            catch (ArgumentException e) { return BadRequest(new { message = e.Message }); }
        }

        [HttpDelete("holidays/{id}")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> DeleteHoliday(string id)
        {
            var change = await impact.TrackAsync(() => calendar.DeleteHolidayAsync(id));
            return change.Result ? Ok(change) : NotFound();
        }

        /// <summary>
        /// The holidays the calendar proposes for a year (the fixed legal list, the religious ones estimated), set
        /// against what it holds, with an outside list beside it when one is configured.
        /// </summary>
        [HttpGet("holidays/proposal/{year:int}")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> Proposal(int year, CancellationToken cancellationToken)
        {
            if (year is < 2000 or > 2070) return BadRequest(new { message = "Année hors du calendrier pris en charge (2000–2070)." });
            var (days, error) = await external.GetAsync(year, cancellationToken);
            return Ok(await calendar.GetProposalAsync(year, days, error, external.Name, external.Enabled));
        }

        /// <summary>Adds the proposed days the calendar does not hold yet: fixed ones confirmed, religious ones provisional.</summary>
        [HttpPost("holidays/proposal/{year:int}")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> ApplyProposal(int year)
        {
            if (year is < 2000 or > 2070) return BadRequest(new { message = "Année hors du calendrier pris en charge (2000–2070)." });
            return Ok(await impact.TrackAsync(() => calendar.ApplyProposalAsync(year)));
        }

        [HttpPut("thresholds/{stage}")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> SaveThreshold(string stage, SaveThresholdRequest request)
        {
            try { return Ok(await calendar.SaveThresholdAsync(stage, request)); }
            catch (ArgumentException e) { return BadRequest(new { message = e.Message }); }
        }

        [HttpDelete("thresholds/{stage}")]
        [RequireRole("Admin", "FunctionalAdmin")]
        public async Task<IActionResult> ResetThreshold(string stage) =>
            await calendar.ResetThresholdAsync(stage) ? NoContent() : NotFound();
    }
}
