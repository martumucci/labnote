using FluentValidation;
using Labnote.Application.Features.ResearchTasks.Dtos;
using Labnote.Domain.Entities;
using static Labnote.Application.Common.Validation.Normalization;

namespace Labnote.Application.Features.ResearchTasks.Validators;

public sealed class UpdateResearchTaskRequestValidator : AbstractValidator<UpdateResearchTaskRequest>
{
    public UpdateResearchTaskRequestValidator()
    {
        // Title and description are checked after trimming, the same way ResearchTask normalizes them.
        // The rule expression is no longer a plain property, so each rule names its field explicitly.
        RuleFor(request => Trimmed(request.Title))
            .NotEmpty()
            .MaximumLength(ResearchTask.TitleMaxLength)
            .OverridePropertyName(nameof(UpdateResearchTaskRequest.Title));

        RuleFor(request => Trimmed(request.Description))
            .MaximumLength(ResearchTask.DescriptionMaxLength)
            .OverridePropertyName(nameof(UpdateResearchTaskRequest.Description));

        RuleFor(request => request.Status)
            .IsInEnum();

        RuleFor(request => request.Category)
            .IsInEnum();
    }
}
