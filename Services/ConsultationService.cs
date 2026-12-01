using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using sigao.api.Consultation;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>What a write of the consultation gave: the result, or why it was refused (the controller picks the status).</summary>
    public sealed record ConsultationOutcome<T>(T? Value, string? Code = null, string? Message = null, Dictionary<string, string>? Errors = null);

    public static class ConsultationOutcome
    {
        public static ConsultationOutcome<T> Ok<T>(T value) => new(value);
        public static ConsultationOutcome<T> Refused<T>(string code, string message, Dictionary<string, string>? errors = null) => new(default, code, message, errors);
    }

    public static class ConsultationErrorCodes
    {
        public const string Validation = "VALIDATION_ERROR";
        public const string Closed = "CONSULTATION_CLOSED";
        public const string FileRefused = "FILE_REFUSED";
        public const string KeyInUse = "SUBMISSION_KEY_IN_USE";
        public const string NotFound = "NOT_FOUND";
        public const string Stale = "STALE_ITEM";
        public const string TooMany = "TOO_MANY_SUBMISSIONS";
    }

    public interface IConsultationService
    {
        Task<QuestionnaireDto> GetQuestionnaireAsync(ClaimsPrincipal caller);
        Task<ConsultationOutcome<ConsultationSubmittedDto>> SubmitAsync(ClaimsPrincipal caller, ConsultationSubmissionRequest request, IReadOnlyList<IFormFile> files);
        Task<List<MySubmissionDto>> MineAsync(ClaimsPrincipal caller);
        Task<bool> CanReviewAsync(ClaimsPrincipal caller);
        Task<PagedResultDto<FeedbackItemDto>> ListItemsAsync(FeedbackItemQuery query);
        Task<FeedbackSummaryDto> SummaryAsync();
        Task<FeedbackSubmissionDto?> GetSubmissionAsync(string id);
        Task<ConsultationOutcome<FeedbackItemDto>> ReviewAsync(ClaimsPrincipal caller, string itemId, FeedbackReviewRequest request);
        /// <summary>The attachment and its content, when the caller is a reviewer or the author; null when not found or not theirs.</summary>
        Task<(FeedbackAttachment Attachment, Stream Content)?> OpenAttachmentAsync(ClaimsPrincipal caller, string attachmentId);
        Task<FeedbackExportDto> ExportAsync(FeedbackItemQuery query);
        Task<List<RuleQuestionResultDto>> RulesAsync();
        Task<bool> DeleteSubmissionAsync(string id);
    }

    /// <summary>
    /// The user consultation held before going into production: participants send their answers and points, reviewers
    /// (Admin, or the ReviewFeedback permission) sort and qualify them. Submissions are feedback, never rules: nothing
    /// here changes a dossier, a workflow rule or a threshold. Every review, export, download and deletion is written to
    /// the audit journal (category Consultation).
    /// </summary>
    public partial class ConsultationService(
        AppDbContext context,
        IFileStorageService fileStorage,
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor,
        ILogger<ConsultationService> logger) : IConsultationService
    {
        private const string StorageFolder = "consultation";
        private const int ExportLimit = 5000;

        private static string? UserIdOf(ClaimsPrincipal caller) => caller.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        /// <summary>Open until the end of Consultation:ClosesAt (a date alone closes at the end of that day, UTC); open when unset.</summary>
        private DateTime? ClosesAt()
        {
            var raw = configuration["Consultation:ClosesAt"];
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at)) return null;
            return at.TimeOfDay == TimeSpan.Zero ? at.Date.AddDays(1) : at;
        }

        private bool IsOpen() => ClosesAt() is not { } closes || DateTime.UtcNow < closes;

        public async Task<QuestionnaireDto> GetQuestionnaireAsync(ClaimsPrincipal caller)
        {
            var id = UserIdOf(caller);
            var user = await context.Users.AsNoTracking().Where(u => u.Id == id)
                .Select(u => new { u.FullName, u.Role, Direction = u.Direction != null ? u.Direction.Name : null }).FirstOrDefaultAsync();
            return new QuestionnaireDto
            {
                Version = Questionnaire.Version,
                Open = IsOpen(),
                ClosesAt = ClosesAt(),
                DefaultService = Questionnaire.DefaultServiceFor(user?.Role),
                UserName = user?.FullName ?? string.Empty,
                DirectionName = user?.Direction,
                CanReview = await CanReviewAsync(caller),
                Steps = Questionnaire.Steps,
                Questions = Questionnaire.Questions,
                ServiceStages = Questionnaire.ServiceStages,
                Themes = Questionnaire.ThemeOptions,
                Stages = Questionnaire.StageOptions,
                Impacts = Questionnaire.ImpactOptions,
                Priorities = Questionnaire.PriorityOptions,
                Statuses = Questionnaire.StatusOptions,
                Services = Questionnaire.ServiceOptions,
            };
        }

        public async Task<bool> CanReviewAsync(ClaimsPrincipal caller)
        {
            if (caller.FindFirst(ClaimTypes.Role)?.Value == UserRoles.Admin) return true;
            var id = UserIdOf(caller);
            if (string.IsNullOrEmpty(id)) return false;
            var user = await context.Users.AsNoTracking().Include(u => u.Permissions).FirstOrDefaultAsync(u => u.Id == id);
            return user is { IsActive: true }
                && Permissions.GetEffectivePermissions(user.Role, user.Permissions).Contains(Permissions.ReviewFeedback);
        }

        // ───────────────────────────── Submission ─────────────────────────────

        public async Task<ConsultationOutcome<ConsultationSubmittedDto>> SubmitAsync(
            ClaimsPrincipal caller, ConsultationSubmissionRequest request, IReadOnlyList<IFormFile> files)
        {
            var userId = UserIdOf(caller)!;
            if (!IsOpen())
                return ConsultationOutcome.Refused<ConsultationSubmittedDto>(ConsultationErrorCodes.Closed, "La consultation est close : les contributions ne sont plus acceptées.");

            if (!Guid.TryParse(request.SubmissionKey, out var key))
                return Invalid(new() { ["submissionKey"] = "Identifiant d’envoi manquant : rechargez la page." });
            var submissionKey = key.ToString("D");

            if (await ExistingAsync(submissionKey) is { } existing)
            {
                return existing.UserId == userId
                    ? ConsultationOutcome.Ok<ConsultationSubmittedDto>(Submitted(existing, alreadyReceived: true))
                    : ConsultationOutcome.Refused<ConsultationSubmittedDto>(ConsultationErrorCodes.KeyInUse, "Identifiant d’envoi déjà utilisé : rechargez la page.");
            }

            // Per person, counted in the database: the API's rate limiter runs before sign-in is read, and behind the
            // web server every caller has the same address. A resent key (above) is not counted.
            var perHour = Math.Max(1, configuration.GetValue("Consultation:SubmissionsPerHour", 5));
            var hourAgo = DateTime.UtcNow.AddHours(-1);
            if (await context.FeedbackSubmissions.CountAsync(s => s.UserId == userId && s.SubmittedAt > hourAgo) >= perHour)
            {
                return ConsultationOutcome.Refused<ConsultationSubmittedDto>(ConsultationErrorCodes.TooMany,
                    $"Vous avez déjà envoyé {perHour} contributions dans l’heure. Réessayez plus tard.");
            }

            var (valid, errors) = QuestionnaireValidator.Validate(request.Answers, request.Items);
            var filesByItem = CheckFiles(files, request.Items?.Count ?? 0, errors);
            if (valid == null || errors.Count > 0) return Invalid(errors);

            var user = await context.Users.AsNoTracking().Where(u => u.Id == userId)
                .Select(u => new { u.FullName, u.Email, u.Role, Direction = u.Direction != null ? u.Direction.Name : null }).FirstAsync();

            string? Answer(string k) => valid.Answers.TryGetValue(k, out var v) ? v[0] : null;
            var submission = new FeedbackSubmission
            {
                SubmissionKey = submissionKey,
                UserId = userId,
                UserName = user.FullName,
                UserEmail = user.Email,
                UserRole = user.Role,
                DirectionName = user.Direction,
                Service = valid.Service,
                ServiceOther = Answer(Questionnaire.ServiceOtherKey),
                Function = Answer(Questionnaire.FunctionKey) ?? string.Empty,
                MayContact = Answer(Questionnaire.MayContactKey) == "OUI",
                FinalComment = Answer(Questionnaire.FinalCommentKey),
                QuestionnaireVersion = Questionnaire.Version,
                SubmittedAt = DateTime.UtcNow,
            };
            var columns = new[] { Questionnaire.ServiceKey, Questionnaire.ServiceOtherKey, Questionnaire.FunctionKey, Questionnaire.MayContactKey, Questionnaire.FinalCommentKey };
            foreach (var (questionKey, values) in valid.Answers.Where(a => !columns.Contains(a.Key)))
            {
                submission.Answers.Add(new FeedbackAnswer
                {
                    QuestionKey = questionKey,
                    Value = Questionnaire.ByKey[questionKey].Type == "multi" ? JsonSerializer.Serialize(values) : values[0],
                });
            }

            var stored = new List<string>();
            try
            {
                for (var i = 0; i < valid.Items.Count; i++)
                {
                    var input = valid.Items[i];
                    var item = new FeedbackItem
                    {
                        Position = i + 1,
                        Step = input.Step!,
                        Theme = input.Theme!,
                        Title = input.Title!,
                        CurrentSituation = input.CurrentSituation!,
                        ExpectedBehaviour = input.ExpectedBehaviour!,
                        Stage = input.Stage!,
                        Impact = input.Impact!,
                        ImpactDetail = input.ImpactDetail,
                        Example = input.Example,
                        Priority = input.Priority!,
                    };
                    foreach (var file in filesByItem.TryGetValue(i, out var list) ? list : [])
                    {
                        var result = await fileStorage.StoreFileAsync(file, StorageFolder);
                        if (!result.Success || result.FilePath == null)
                        {
                            await DeleteFilesAsync(stored);
                            return Invalid(new() { [$"items[{i}].attachments"] = FileStorageService.IsFileRefusal(result.ErrorCode) && result.ErrorMessage != null
                                ? result.ErrorMessage
                                : $"La pièce jointe « {file.FileName} » n’a pas pu être enregistrée. Réessayez." }, ConsultationErrorCodes.FileRefused);
                        }
                        stored.Add(result.FilePath);
                        item.Attachments.Add(new FeedbackAttachment
                        {
                            FileName = Path.GetFileName(file.FileName),
                            StoredPath = result.FilePath,
                            ContentType = ContentTypeOf(file.FileName),
                            Size = file.Length,
                        });
                    }
                    submission.Items.Add(item);
                }

                context.FeedbackSubmissions.Add(submission);
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // the same key sent twice at once (double click, retry): the other request saved it
                context.ChangeTracker.Clear();
                await DeleteFilesAsync(stored);
                var raced = await ExistingAsync(submissionKey);
                if (raced == null) throw;
                return raced.UserId == userId
                    ? ConsultationOutcome.Ok<ConsultationSubmittedDto>(Submitted(raced, alreadyReceived: true))
                    : ConsultationOutcome.Refused<ConsultationSubmittedDto>(ConsultationErrorCodes.KeyInUse, "Identifiant d’envoi déjà utilisé : rechargez la page.");
            }
            catch
            {
                await DeleteFilesAsync(stored);
                throw;
            }

            var dto = Submitted(submission, alreadyReceived: false);
            await AuditAsync(ConsultationAuditOperations.Submit, "FeedbackSubmission", submission.Id, dto.Reference,
                new { reference = dto.Reference, service = submission.Service, items = dto.ItemCount, attachments = dto.AttachmentCount });
            logger.LogInformation("Consultation submission {Reference} received: {ItemCount} points, {AttachmentCount} attachments",
                dto.Reference, dto.ItemCount, dto.AttachmentCount);
            return ConsultationOutcome.Ok<ConsultationSubmittedDto>(dto);
        }

        private static ConsultationOutcome<ConsultationSubmittedDto> Invalid(Dictionary<string, string> errors, string code = ConsultationErrorCodes.Validation) =>
            ConsultationOutcome.Refused<ConsultationSubmittedDto>(code, errors.Values.FirstOrDefault() ?? "Contribution invalide.", errors);

        private Task<FeedbackSubmission?> ExistingAsync(string submissionKey) =>
            context.FeedbackSubmissions.AsNoTracking().Include(s => s.Items).ThenInclude(i => i.Attachments)
                .FirstOrDefaultAsync(s => s.SubmissionKey == submissionKey);

        private static ConsultationSubmittedDto Submitted(FeedbackSubmission s, bool alreadyReceived) => new()
        {
            Id = s.Id,
            Reference = s.Reference,
            SubmittedAt = s.SubmittedAt,
            ItemCount = s.Items.Count,
            AttachmentCount = s.Items.Sum(i => i.Attachments.Count),
            AlreadyReceived = alreadyReceived,
        };

        /// <summary>Files arrive as "item-{index}" parts: images or PDF, a few per point, small, and a cap for the whole request.</summary>
        private static Dictionary<int, List<IFormFile>> CheckFiles(IReadOnlyList<IFormFile> files, int itemCount, Dictionary<string, string> errors)
        {
            var byItem = new Dictionary<int, List<IFormFile>>();
            long total = 0;
            foreach (var file in files)
            {
                var match = ItemFilePart().Match(file.Name ?? string.Empty);
                if (!match.Success || !int.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, out var index) || index >= itemCount)
                {
                    errors["attachments"] = "Pièce jointe rattachée à aucun point.";
                    continue;
                }
                var field = $"items[{index}].attachments";
                var extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
                if (!Questionnaire.AttachmentExtensions.Contains(extension))
                    errors[field] = $"« {file.FileName} » : seuls les fichiers PNG, JPG et PDF sont acceptés.";
                else if (file.Length <= 0)
                    errors[field] = $"« {file.FileName} » est vide.";
                else if (file.Length > Questionnaire.MaxAttachmentBytes)
                    errors[field] = $"« {file.FileName} » dépasse {Questionnaire.MaxAttachmentBytes / (1024 * 1024)} Mo.";
                var list = byItem.TryGetValue(index, out var l) ? l : byItem[index] = [];
                list.Add(file);
                if (list.Count > Questionnaire.MaxAttachmentsPerItem)
                    errors[field] = $"{Questionnaire.MaxAttachmentsPerItem} pièces jointes au plus par point.";
                total += file.Length;
            }
            if (total > Questionnaire.MaxRequestAttachmentBytes)
                errors["attachments"] = $"Les pièces jointes dépassent {Questionnaire.MaxRequestAttachmentBytes / (1024 * 1024)} Mo au total.";
            return byItem;
        }

        [GeneratedRegex(@"^item-(\d{1,3})$")]
        private static partial Regex ItemFilePart();

        private static string ContentTypeOf(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg",
        };

        private async Task DeleteFilesAsync(IEnumerable<string> paths)
        {
            foreach (var path in paths) await fileStorage.DeleteFileAsync(path);
        }

        public async Task<List<MySubmissionDto>> MineAsync(ClaimsPrincipal caller)
        {
            var id = UserIdOf(caller);
            var rows = await context.FeedbackSubmissions.AsNoTracking().Where(s => s.UserId == id)
                .Include(s => s.Items).ThenInclude(i => i.Attachments)
                .OrderByDescending(s => s.SubmittedAt).ToListAsync();
            return rows.Select(s => new MySubmissionDto
            {
                Id = s.Id,
                Reference = s.Reference,
                SubmittedAt = s.SubmittedAt,
                Items = s.Items.OrderBy(i => i.Position).Select(i => new MyItemDto
                {
                    Id = i.Id,
                    Reference = $"{s.Reference}-{i.Position}",
                    Title = i.Title,
                    Theme = i.Theme,
                    Status = i.Status,
                    PublicNote = i.PublicNote,
                    Attachments = i.Attachments.Select(AttachmentDto).ToList(),
                }).ToList(),
            }).ToList();
        }

        // ───────────────────────────── Review ─────────────────────────────

        private IQueryable<FeedbackItem> Filtered(FeedbackItemQuery q)
        {
            var rows = context.FeedbackItems.AsNoTracking().AsQueryable();
            if (!PageRequest.IsAny(q.Service)) rows = rows.Where(i => i.Submission!.Service == q.Service!.Trim());
            if (!PageRequest.IsAny(q.Theme)) rows = rows.Where(i => (i.ReviewTheme ?? i.Theme) == q.Theme!.Trim());
            if (!PageRequest.IsAny(q.Stage)) rows = rows.Where(i => (i.ReviewStage ?? i.Stage) == q.Stage!.Trim());
            if (!PageRequest.IsAny(q.Priority)) rows = rows.Where(i => i.Priority == q.Priority!.Trim());
            if (!PageRequest.IsAny(q.ReviewPriority))
                rows = q.ReviewPriority!.Trim() == "none" ? rows.Where(i => i.ReviewPriority == null) : rows.Where(i => i.ReviewPriority == q.ReviewPriority.Trim());
            if (!PageRequest.IsAny(q.Status)) rows = rows.Where(i => i.Status == q.Status!.Trim());
            if (q.From is { } from) rows = rows.Where(i => i.Submission!.SubmittedAt >= from.Date);
            if (q.To is { } to) rows = rows.Where(i => i.Submission!.SubmittedAt < to.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var text = q.Search.Trim();
                var reference = ReferencePattern().Match(text);
                if (reference.Success && int.TryParse(reference.Groups[1].Value, CultureInfo.InvariantCulture, out var number))
                {
                    rows = rows.Where(i => i.Submission!.Number == number);
                }
                else
                {
                    rows = rows.Where(i => i.Title.Contains(text) || i.CurrentSituation.Contains(text) || i.ExpectedBehaviour.Contains(text)
                        || i.Submission!.UserName.Contains(text) || (i.RequirementRef != null && i.RequirementRef.Contains(text)));
                }
            }
            return q.Sort switch
            {
                "priority" => rows.OrderBy(i => (i.ReviewPriority ?? i.Priority) == "BLOQUANT" ? 0 : (i.ReviewPriority ?? i.Priority) == "IMPORTANT" ? 1 : 2)
                    .ThenByDescending(i => i.Submission!.SubmittedAt).ThenBy(i => i.Position),
                "oldest" => rows.OrderBy(i => i.Submission!.SubmittedAt).ThenBy(i => i.Position),
                _ => rows.OrderByDescending(i => i.Submission!.SubmittedAt).ThenBy(i => i.Position),
            };
        }

        [GeneratedRegex(@"^CONS-\d{4}-(\d{1,9})(?:-\d+)?$", RegexOptions.IgnoreCase)]
        private static partial Regex ReferencePattern();

        public async Task<PagedResultDto<FeedbackItemDto>> ListItemsAsync(FeedbackItemQuery query)
        {
            var (page, pageSize) = PageRequest.Normalize(query.Page, query.PageSize);
            var rows = Filtered(query);
            var total = await rows.CountAsync();
            var items = await rows.Include(i => i.Submission).Include(i => i.Attachments)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return new PagedResultDto<FeedbackItemDto> { Items = await ToDtosAsync(items), Total = total };
        }

        private async Task<List<FeedbackItemDto>> ToDtosAsync(IReadOnlyCollection<FeedbackItem> items)
        {
            var duplicateIds = items.Where(i => i.DuplicateOfId != null).Select(i => i.DuplicateOfId!).Distinct().ToList();
            var duplicates = duplicateIds.Count == 0
                ? new Dictionary<string, string>()
                : (await context.FeedbackItems.AsNoTracking().Where(i => duplicateIds.Contains(i.Id))
                    .Select(i => new { i.Id, i.Position, i.Submission!.SubmittedAt, i.Submission.Number }).ToListAsync())
                    .ToDictionary(d => d.Id, d => $"{ConsultationReferences.Of(d.SubmittedAt, d.Number)}-{d.Position}");
            return items.Select(i => ToDto(i, i.DuplicateOfId != null && duplicates.TryGetValue(i.DuplicateOfId, out var r) ? r : null)).ToList();
        }

        private static FeedbackItemDto ToDto(FeedbackItem i, string? duplicateOfReference)
        {
            var s = i.Submission!;
            return new FeedbackItemDto
            {
                Id = i.Id,
                Reference = $"{s.Reference}-{i.Position}",
                SubmissionId = s.Id,
                SubmissionReference = s.Reference,
                SubmittedAt = s.SubmittedAt,
                AuthorName = s.UserName,
                AuthorEmail = s.MayContact ? s.UserEmail : null,
                Service = s.Service,
                ServiceOther = s.ServiceOther,
                Function = s.Function,
                DirectionName = s.DirectionName,
                MayContact = s.MayContact,
                Step = i.Step,
                Theme = i.Theme,
                Title = i.Title,
                CurrentSituation = i.CurrentSituation,
                ExpectedBehaviour = i.ExpectedBehaviour,
                Stage = i.Stage,
                Impact = i.Impact,
                ImpactDetail = i.ImpactDetail,
                Example = i.Example,
                Priority = i.Priority,
                Status = i.Status,
                ReviewPriority = i.ReviewPriority,
                ReviewTheme = i.ReviewTheme,
                ReviewStage = i.ReviewStage,
                DuplicateOfId = i.DuplicateOfId,
                DuplicateOfReference = duplicateOfReference,
                ReviewNote = i.ReviewNote,
                PublicNote = i.PublicNote,
                RequirementRef = i.RequirementRef,
                ReviewedByName = i.ReviewedByName,
                ReviewedAt = i.ReviewedAt,
                RowVersion = Convert.ToBase64String(i.RowVersion),
                Attachments = i.Attachments.OrderBy(a => a.UploadedAt).Select(AttachmentDto).ToList(),
            };
        }

        private static FeedbackAttachmentDto AttachmentDto(FeedbackAttachment a) =>
            new() { Id = a.Id, FileName = a.FileName, ContentType = a.ContentType, Size = a.Size };

        public async Task<FeedbackSummaryDto> SummaryAsync()
        {
            var items = context.FeedbackItems.AsNoTracking();
            return new FeedbackSummaryDto
            {
                Submissions = await context.FeedbackSubmissions.CountAsync(),
                Participants = await context.FeedbackSubmissions.Select(s => s.UserId).Distinct().CountAsync(),
                Items = await items.CountAsync(),
                Blocking = await items.CountAsync(i => (i.ReviewPriority ?? i.Priority) == "BLOQUANT"
                    && i.Status != FeedbackStatuses.OutOfScope && i.Status != FeedbackStatuses.Duplicate && i.Status != FeedbackStatuses.Done),
                ByStatus = await items.GroupBy(i => i.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count),
                ByService = await items.GroupBy(i => i.Submission!.Service).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count),
            };
        }

        public async Task<FeedbackSubmissionDto?> GetSubmissionAsync(string id)
        {
            var s = await context.FeedbackSubmissions.AsNoTracking()
                .Include(x => x.Answers).Include(x => x.Items).ThenInclude(i => i.Attachments)
                .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return null;
            foreach (var item in s.Items) item.Submission = s;
            return new FeedbackSubmissionDto
            {
                Id = s.Id,
                Reference = s.Reference,
                SubmittedAt = s.SubmittedAt,
                AuthorName = s.UserName,
                AuthorEmail = s.MayContact ? s.UserEmail : null,
                AuthorRole = s.UserRole,
                DirectionName = s.DirectionName,
                Service = s.Service,
                ServiceOther = s.ServiceOther,
                Function = s.Function,
                MayContact = s.MayContact,
                FinalComment = s.FinalComment,
                QuestionnaireVersion = s.QuestionnaireVersion,
                Answers = AnswersOf(s),
                Items = await ToDtosAsync(s.Items.OrderBy(i => i.Position).ToList()),
            };
        }

        /// <summary>Every answer of a submission as lists of values, the profile columns included.</summary>
        private static Dictionary<string, List<string>> AnswersOf(FeedbackSubmission s)
        {
            var answers = s.Answers.ToDictionary(a => a.QuestionKey, a => ValuesOf(a));
            answers[Questionnaire.ServiceKey] = [s.Service];
            if (s.ServiceOther != null) answers[Questionnaire.ServiceOtherKey] = [s.ServiceOther];
            answers[Questionnaire.FunctionKey] = [s.Function];
            answers[Questionnaire.MayContactKey] = [s.MayContact ? "OUI" : "NON"];
            if (s.FinalComment != null) answers[Questionnaire.FinalCommentKey] = [s.FinalComment];
            return answers;
        }

        private static List<string> ValuesOf(FeedbackAnswer a) =>
            Questionnaire.ByKey.TryGetValue(a.QuestionKey, out var q) && q.Type == "multi"
                ? JsonSerializer.Deserialize<List<string>>(a.Value) ?? []
                : [a.Value];

        public async Task<ConsultationOutcome<FeedbackItemDto>> ReviewAsync(ClaimsPrincipal caller, string itemId, FeedbackReviewRequest request)
        {
            var item = await context.FeedbackItems.Include(i => i.Submission).Include(i => i.Attachments).FirstOrDefaultAsync(i => i.Id == itemId);
            if (item == null) return ConsultationOutcome.Refused<FeedbackItemDto>(ConsultationErrorCodes.NotFound, "Point introuvable.");

            const string StaleMessage = "Ce point a été modifié par quelqu’un d’autre entre-temps : rechargez-le avant d’enregistrer.";
            if (request.RowVersion != Convert.ToBase64String(item.RowVersion))
                return ConsultationOutcome.Refused<FeedbackItemDto>(ConsultationErrorCodes.Stale, StaleMessage);

            var errors = new Dictionary<string, string>();
            string? Choice(string field, string? value, IEnumerable<QuestionOption> allowed, bool required = false)
            {
                var v = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                if (v == null) { if (required) errors[field] = "Ce champ est obligatoire."; return null; }
                if (allowed.All(o => o.Value != v)) errors[field] = "Valeur inconnue.";
                return v;
            }
            string? Text(string field, string? value, int max, bool singleLine = false)
            {
                var v = QuestionnaireValidator.Clean(value, singleLine);
                if (v.Length > max) errors[field] = $"{max} caractères au maximum.";
                return v.Length == 0 ? null : v;
            }

            var status = Choice("status", request.Status, Questionnaire.StatusOptions, required: true);
            var reviewPriority = Choice("reviewPriority", request.ReviewPriority, Questionnaire.PriorityOptions);
            var reviewTheme = Choice("reviewTheme", request.ReviewTheme, Questionnaire.ThemeOptions);
            var reviewStage = Choice("reviewStage", request.ReviewStage, Questionnaire.StageOptions);
            var reviewNote = Text("reviewNote", request.ReviewNote, 2000);
            var publicNote = Text("publicNote", request.PublicNote, 1000);
            var requirementRef = Text("requirementRef", request.RequirementRef, 40, singleLine: true);
            string? duplicateOf = null;
            if (status == FeedbackStatuses.Duplicate)
            {
                duplicateOf = string.IsNullOrWhiteSpace(request.DuplicateOfId) ? null : request.DuplicateOfId.Trim();
                if (duplicateOf == null) errors["duplicateOfId"] = "Indiquez le point dont celui-ci est le doublon.";
                else if (duplicateOf == item.Id) errors["duplicateOfId"] = "Un point ne peut pas être le doublon de lui-même.";
                else if (!await context.FeedbackItems.AnyAsync(i => i.Id == duplicateOf)) errors["duplicateOfId"] = "Point introuvable.";
            }
            if (errors.Count > 0)
                return ConsultationOutcome.Refused<FeedbackItemDto>(ConsultationErrorCodes.Validation, errors.Values.First(), errors);

            var before = new { item.Status, item.ReviewPriority, item.ReviewTheme, item.ReviewStage, item.DuplicateOfId, item.RequirementRef };
            var notesChanged = item.ReviewNote != reviewNote || item.PublicNote != publicNote;
            item.Status = status!;
            item.ReviewPriority = reviewPriority;
            item.ReviewTheme = reviewTheme;
            item.ReviewStage = reviewStage;
            item.DuplicateOfId = duplicateOf;
            item.ReviewNote = reviewNote;
            item.PublicNote = publicNote;
            item.RequirementRef = requirementRef;
            var reviewerId = UserIdOf(caller);
            item.ReviewedById = reviewerId;
            item.ReviewedByName = await context.Users.AsNoTracking().Where(u => u.Id == reviewerId).Select(u => u.FullName).FirstOrDefaultAsync();
            item.ReviewedAt = DateTime.UtcNow;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ConsultationOutcome.Refused<FeedbackItemDto>(ConsultationErrorCodes.Stale, StaleMessage);
            }

            var reference = $"{item.Submission!.Reference}-{item.Position}";
            var changes = new Dictionary<string, object?>();
            void Changed(string name, string? was, string? now)
            {
                if (was != now) changes[name] = new { before = was, after = now };
            }
            Changed("status", before.Status, item.Status);
            Changed("reviewPriority", before.ReviewPriority, item.ReviewPriority);
            Changed("reviewTheme", before.ReviewTheme, item.ReviewTheme);
            Changed("reviewStage", before.ReviewStage, item.ReviewStage);
            Changed("duplicateOfId", before.DuplicateOfId, item.DuplicateOfId);
            Changed("requirementRef", before.RequirementRef, item.RequirementRef);
            if (notesChanged) changes["notes"] = "modifiées";
            await AuditAsync(ConsultationAuditOperations.Review, "FeedbackItem", item.Id, reference, changes);

            return ConsultationOutcome.Ok<FeedbackItemDto>((await ToDtosAsync([item]))[0]);
        }

        public async Task<(FeedbackAttachment Attachment, Stream Content)?> OpenAttachmentAsync(ClaimsPrincipal caller, string attachmentId)
        {
            var attachment = await context.FeedbackAttachments.AsNoTracking().Include(a => a.Item).ThenInclude(i => i!.Submission)
                .FirstOrDefaultAsync(a => a.Id == attachmentId);
            if (attachment == null) return null;
            var isAuthor = attachment.Item!.Submission!.UserId == UserIdOf(caller);
            if (!isAuthor && !await CanReviewAsync(caller)) return null;
            var stream = await fileStorage.GetFileStreamAsync(attachment.StoredPath);
            if (stream == null)
            {
                logger.LogWarning("Consultation attachment {AttachmentId} has no file on disk", attachmentId);
                return null;
            }
            if (!isAuthor)
            {
                await AuditAsync(ConsultationAuditOperations.AttachmentDownload, "FeedbackAttachment", attachment.Id, attachment.FileName,
                    new { item = $"{attachment.Item.Submission.Reference}-{attachment.Item.Position}" });
            }
            return (attachment, stream);
        }

        public async Task<FeedbackExportDto> ExportAsync(FeedbackItemQuery query)
        {
            var rows = Filtered(query);
            var total = await rows.CountAsync();
            var items = await rows.Include(i => i.Submission).Include(i => i.Attachments).Take(ExportLimit).ToListAsync();
            var submissionIds = items.Select(i => i.SubmissionId).Distinct().ToList();
            var submissions = await context.FeedbackSubmissions.AsNoTracking().Where(s => submissionIds.Contains(s.Id))
                .Include(s => s.Answers).OrderBy(s => s.Number).ToListAsync();
            await AuditAsync(ConsultationAuditOperations.Export, "FeedbackItem", "export", $"{items.Count} points",
                new { query.Service, query.Theme, query.Stage, query.Priority, query.ReviewPriority, query.Status, query.From, query.To, query.Search, count = items.Count });
            return new FeedbackExportDto
            {
                Items = await ToDtosAsync(items),
                Submissions = submissions.Select(s => new FeedbackSubmissionDto
                {
                    Id = s.Id,
                    Reference = s.Reference,
                    SubmittedAt = s.SubmittedAt,
                    AuthorName = s.UserName,
                    AuthorEmail = s.MayContact ? s.UserEmail : null,
                    AuthorRole = s.UserRole,
                    DirectionName = s.DirectionName,
                    Service = s.Service,
                    ServiceOther = s.ServiceOther,
                    Function = s.Function,
                    MayContact = s.MayContact,
                    FinalComment = s.FinalComment,
                    QuestionnaireVersion = s.QuestionnaireVersion,
                    Answers = AnswersOf(s),
                }).ToList(),
                Truncated = total > items.Count,
            };
        }

        public async Task<List<RuleQuestionResultDto>> RulesAsync()
        {
            var ruleQuestions = Questionnaire.Questions.Where(q => q.RuleToConfirm).ToList();
            // the details written beside a rule answer: the questions shown by it (« Montant », « Texte de référence »…)
            var details = ruleQuestions.ToDictionary(q => q.Key, q => Questionnaire.Questions
                .Where(d => d.ShowIf != null && d.ShowIf.Any(c => c.Key == q.Key) && d.Type is "text" or "textarea").ToList());
            var keys = ruleQuestions.Select(q => q.Key).Concat(details.Values.SelectMany(d => d).Select(d => d.Key)).ToList();
            var answers = await context.FeedbackAnswers.AsNoTracking().Where(a => keys.Contains(a.QuestionKey))
                .Select(a => new { a.QuestionKey, a.Value, a.Submission!.Service, a.Submission.SubmittedAt, a.Submission.Number }).ToListAsync();

            return ruleQuestions.Select(q =>
            {
                var result = new RuleQuestionResultDto { Key = q.Key, Label = q.Label, Type = q.Type };
                var mine = answers.Where(a => a.QuestionKey == q.Key).ToList();
                result.Respondents = mine.Count;
                foreach (var a in mine)
                {
                    if (q.Type == "number")
                    {
                        if (int.TryParse(a.Value, CultureInfo.InvariantCulture, out var n))
                            (result.Numbers.TryGetValue(a.Service, out var l) ? l : result.Numbers[a.Service] = []).Add(n);
                        continue;
                    }
                    var values = q.Type == "multi" ? JsonSerializer.Deserialize<List<string>>(a.Value) ?? [] : [a.Value];
                    foreach (var v in values)
                    {
                        var byService = result.Counts.TryGetValue(v, out var c) ? c : result.Counts[v] = [];
                        byService[a.Service] = byService.GetValueOrDefault(a.Service) + 1;
                    }
                }
                result.Texts = details[q.Key].SelectMany(d => answers.Where(a => a.QuestionKey == d.Key).Select(a => new RuleTextDto
                {
                    Service = a.Service,
                    SubmissionReference = ConsultationReferences.Of(a.SubmittedAt, a.Number),
                    Label = d.Label,
                    Value = a.Value,
                })).OrderBy(t => t.SubmissionReference, StringComparer.Ordinal).ToList();
                return result;
            }).ToList();
        }

        public async Task<bool> DeleteSubmissionAsync(string id)
        {
            var submission = await context.FeedbackSubmissions.Include(s => s.Items).ThenInclude(i => i.Attachments).FirstOrDefaultAsync(s => s.Id == id);
            if (submission == null) return false;
            var paths = submission.Items.SelectMany(i => i.Attachments).Select(a => a.StoredPath).ToList();
            var itemIds = submission.Items.Select(i => i.Id).ToList();
            // points of other submissions marked as duplicates of these ones lose the link, not their status
            await context.FeedbackItems.Where(i => i.DuplicateOfId != null && itemIds.Contains(i.DuplicateOfId))
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.DuplicateOfId, (string?)null));
            context.FeedbackSubmissions.Remove(submission);
            await context.SaveChangesAsync();
            await DeleteFilesAsync(paths);
            await AuditAsync(ConsultationAuditOperations.Delete, "FeedbackSubmission", submission.Id, submission.Reference,
                new { reference = submission.Reference, author = submission.UserName, items = itemIds.Count, attachments = paths.Count });
            return true;
        }

        /// <summary>Writes a consultation event to the audit journal (category Consultation). Never throws.</summary>
        private async Task AuditAsync(string operation, string resourceType, string resourceId, string resourceName, object? metadata)
        {
            try
            {
                var http = httpContextAccessor.HttpContext;
                var user = http?.User;
                context.AuditLogs.Add(new AuditLog
                {
                    Timestamp = DateTime.UtcNow,
                    UserId = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous",
                    UserEmail = user?.FindFirst(ClaimTypes.Email)?.Value,
                    UserRole = user?.FindFirst(ClaimTypes.Role)?.Value,
                    Operation = operation,
                    ResourceType = resourceType,
                    ResourceId = resourceId,
                    ResourceName = resourceName,
                    Result = AuditResults.Success,
                    ClientIpAddress = http?.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = http?.Request.Headers.UserAgent.ToString(),
                    RequestId = http?.TraceIdentifier,
                    Metadata = metadata == null ? null : JsonSerializer.Serialize(metadata),
                    Category = ConsultationAuditOperations.Category,
                    Severity = operation == ConsultationAuditOperations.Delete ? AuditSeverity.Medium : AuditSeverity.Information,
                });
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not write audit entry {Operation} for {ResourceId}", operation, resourceId);
            }
        }
    }
}
