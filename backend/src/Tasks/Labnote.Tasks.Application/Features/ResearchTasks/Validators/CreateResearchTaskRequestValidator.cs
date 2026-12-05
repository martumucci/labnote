using FluentValidation;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Domain.Entities;
using static Labnote.SharedKernel.Validation.Normalization;

namespace Labnote.Tasks.Application.Features.ResearchTasks.Validators;

public sealed class CreateResearchTaskRequestValidator : AbstractValidator<CreateResearchTaskRequest>
{
    public CreateResearchTaskRequestValidator()
    {
        // Title and description are checked after trimming, the same way ResearchTask normalizes them.
        // The rule expression is no longer a plain property, so each rule names its field explicitly.
        RuleFor(request => Trimmed(request.Title))
            .NotEmpty()
            .MaximumLength(ResearchTask.TitleMaxLength)
            .OverridePropertyName(nameof(CreateResearchTaskRequest.Title));

        RuleFor(request => Trimmed(request.Description))
            .MaximumLength(ResearchTask.DescriptionMaxLength)
            .OverridePropertyName(nameof(CreateResearchTaskRequest.Description));

        RuleFor(request => request.Category)
            .IsInEnum();
    }
}
