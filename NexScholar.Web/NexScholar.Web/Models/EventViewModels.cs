using System.ComponentModel.DataAnnotations;

namespace NexScholar.Web.Models;

public class EventSessionInput
{
    public int SessionID { get; set; }

    [StringLength(120)]
    [Display(Name = "Session / Slot Label")]
    public string? SessionTitle { get; set; }

    [Required]
    [Display(Name = "Starts At")]
    public DateTime StartsAt { get; set; }

    [Required]
    [Display(Name = "Ends At")]
    public DateTime EndsAt { get; set; }

    [Required]
    [Display(Name = "Mode")]
    public string DeliveryMode { get; set; } = DeliveryModes.Physical;

    [StringLength(250)]
    public string? Venue { get; set; }

    [StringLength(500)]
    [Display(Name = "Meeting Link")]
    public string? MeetingLink { get; set; }
}

public class EventFormViewModel : IValidatableObject
{
    public int EventID { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0, 99999.99, ErrorMessage = "Fee must be RM 0.00 or higher.")]
    [Display(Name = "Fee (MYR)")]
    public decimal FeeRM { get; set; } = 0m;

    [Required]
    [Range(1, 10000)]
    public int Capacity { get; set; } = 30;

    [Required]
    [Display(Name = "Registration Deadline")]
    public DateTime RegistrationDeadline { get; set; }

    [Display(Name = "Assign Trainer")]
    public string? TrainerID { get; set; }

    [Display(Name = "Initial Status")]
    public string InitialStatus { get; set; } = EventStatuses.Draft;

    // Read-only context for Edit view
    public string? CurrentStatus { get; set; }
    public string? RowVersionBase64 { get; set; }

    public List<EventSessionInput> Sessions { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Sessions == null || Sessions.Count == 0)
        {
            yield return new ValidationResult(
                "Please add at least one session or time slot.",
                [nameof(Sessions)]);
            yield break;
        }

        for (var i = 0; i < Sessions.Count; i++)
        {
            var s = Sessions[i];
            var slotLabel = string.IsNullOrWhiteSpace(s.SessionTitle)
                ? $"Session {i + 1}"
                : s.SessionTitle.Trim();

            if (s.EndsAt <= s.StartsAt)
            {
                yield return new ValidationResult(
                    $"{slotLabel}: end time must be after start time.",
                    [$"Sessions[{i}].EndsAt"]);
            }

            if (s.DeliveryMode == DeliveryModes.Physical)
            {
                if (string.IsNullOrWhiteSpace(s.Venue))
                {
                    yield return new ValidationResult(
                        $"{slotLabel}: venue is required for a physical session.",
                        [$"Sessions[{i}].Venue"]);
                }
            }
            else if (s.DeliveryMode == DeliveryModes.Online)
            {
                if (string.IsNullOrWhiteSpace(s.MeetingLink))
                {
                    yield return new ValidationResult(
                        $"{slotLabel}: meeting link is required for an online session.",
                        [$"Sessions[{i}].MeetingLink"]);
                }
                else if (!Uri.TryCreate(s.MeetingLink.Trim(), UriKind.Absolute, out var uri) ||
                         (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    yield return new ValidationResult(
                        $"{slotLabel}: meeting link must be a valid http:// or https:// URL.",
                        [$"Sessions[{i}].MeetingLink"]);
                }
            }
            else
            {
                yield return new ValidationResult(
                    $"{slotLabel}: delivery mode must be Physical or Online.",
                    [$"Sessions[{i}].DeliveryMode"]);
            }
        }

        var earliestStart = Sessions.Min(s => s.StartsAt);
        if (RegistrationDeadline >= earliestStart)
        {
            yield return new ValidationResult(
                "Registration deadline must be before the first session starts.",
                [nameof(RegistrationDeadline)]);
        }
    }
}