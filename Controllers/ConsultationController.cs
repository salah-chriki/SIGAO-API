using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Attributes;
using sigao.api.DTOs;
using sigao.api.Services;

namespace sigao.api.Controllers
{
    /// <summary>
    /// The user consultation before production (« Consultation SIGAO »). Every signed-in user answers the
    /// questionnaire and sees their own contributions; reviewers (Admin, or the ReviewFeedback permission, read from the
    /// database on each request) list, qualify, export and download them. Nothing here changes the workflow.
    /// </summary>
    [ApiController]
    [Route("api/consultation")]
    [Authorize]
    public class ConsultationController(IConsultationService consultation) : ControllerBase
    {
        private const long MaxRequestBytes = 20L * 1024 * 1024;
        private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

        [HttpGet("questionnaire")]
        public async Task<ActionResult<QuestionnaireDto>> Questionnaire() => Ok(await consultation.GetQuestionnaireAsync(User));

        /// <summary>
        /// One contribution: a multipart form with the JSON "payload" (ConsultationSubmissionRequest) and the files as
        /// "item-{index}" parts. All saved or nothing; the same submissionKey sent again answers with the first one.
        /// </summary>
        [HttpPost("submissions")]
        [RequestSizeLimit(MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
        public async Task<IActionResult> Submit()
        {
            if (!Request.HasFormContentType)
                return Refusal(400, ConsultationErrorCodes.Validation, "Contribution illisible : envoyez-la depuis le questionnaire.");
            var form = await Request.ReadFormAsync();
            ConsultationSubmissionRequest? payload;
            try
            {
                payload = JsonSerializer.Deserialize<ConsultationSubmissionRequest>(form["payload"].ToString(), PayloadOptions);
            }
            catch (JsonException)
            {
                payload = null;
            }
            if (payload == null)
                return Refusal(400, ConsultationErrorCodes.Validation, "Contribution illisible : envoyez-la depuis le questionnaire.");

            var outcome = await consultation.SubmitAsync(User, payload, form.Files.ToList());
            if (outcome.Value is { } submitted)
                return submitted.AlreadyReceived ? Ok(submitted) : StatusCode(StatusCodes.Status201Created, submitted);
            return Refusal(StatusOf(outcome.Code), outcome.Code!, outcome.Message!, outcome.Errors);
        }

        [HttpGet("submissions/mine")]
        public async Task<ActionResult<List<MySubmissionDto>>> Mine() => Ok(await consultation.MineAsync(User));

        /// <summary>A file joined to a point: its author, or a reviewer. Always downloaded, never shown inline.</summary>
        [HttpGet("attachments/{id}")]
        public async Task<IActionResult> Attachment(string id)
        {
            var opened = await consultation.OpenAttachmentAsync(User, id);
            if (opened is not { } file) return NotFound();
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(file.Content, file.Attachment.ContentType, file.Attachment.FileName);
        }

        // ───────────── reviewers ─────────────

        [HttpGet("items")]
        public async Task<IActionResult> Items([FromQuery] FeedbackItemQuery query) =>
            await ForReviewers(async () => Ok(await consultation.ListItemsAsync(query)));

        [HttpGet("items/summary")]
        public async Task<IActionResult> Summary() => await ForReviewers(async () => Ok(await consultation.SummaryAsync()));

        [HttpGet("submissions/{id}")]
        public async Task<IActionResult> Submission(string id) => await ForReviewers(async () =>
            await consultation.GetSubmissionAsync(id) is { } submission ? Ok(submission) : NotFound());

        [HttpPatch("items/{id}")]
        public async Task<IActionResult> Review(string id, FeedbackReviewRequest request) => await ForReviewers(async () =>
        {
            var outcome = await consultation.ReviewAsync(User, id, request);
            return outcome.Value is { } item ? Ok(item) : Refusal(StatusOf(outcome.Code), outcome.Code!, outcome.Message!, outcome.Errors);
        });

        [HttpGet("export")]
        public async Task<IActionResult> Export([FromQuery] FeedbackItemQuery query) =>
            await ForReviewers(async () => Ok(await consultation.ExportAsync(query)));

        [HttpGet("rules")]
        public async Task<IActionResult> Rules() => await ForReviewers(async () => Ok(await consultation.RulesAsync()));

        /// <summary>Removes a submission, its points and files (abusive content). Administrator only.</summary>
        [HttpDelete("submissions/{id}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> Delete(string id) => await consultation.DeleteSubmissionAsync(id) ? NoContent() : NotFound();

        private async Task<IActionResult> ForReviewers(Func<Task<IActionResult>> action) =>
            await consultation.CanReviewAsync(User)
                ? await action()
                : Refusal(403, "FORBIDDEN", "Vous n’avez pas le droit de consulter les contributions.");

        private static int StatusOf(string? code) => code switch
        {
            ConsultationErrorCodes.Closed or ConsultationErrorCodes.KeyInUse or ConsultationErrorCodes.Stale => 409,
            ConsultationErrorCodes.TooMany => 429,
            ConsultationErrorCodes.NotFound => 404,
            _ => 400,
        };

        private ObjectResult Refusal(int status, string code, string message, Dictionary<string, string>? errors = null) =>
            StatusCode(status, new
            {
                error = new { code, message },
                errors = errors?.ToDictionary(e => e.Key, e => new[] { e.Value }),
            });
    }
}
