using FluentValidation;
using YuviAI.Application.DTOs.Conversations;

namespace YuviAI.Application.Validators;

public sealed class ConversationQueryValidator : AbstractValidator<ConversationQuery>
{
    public ConversationQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.Search)
            .MaximumLength(200).WithMessage("Search query cannot exceed 200 characters.");
    }
}

public sealed class CreateConversationRequestValidator : AbstractValidator<CreateConversationRequest>
{
    public CreateConversationRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");
    }
}

public sealed class UpdateConversationRequestValidator : AbstractValidator<UpdateConversationRequest>
{
    public UpdateConversationRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => x.Title is not null || x.IsPinned is not null)
            .WithMessage("Provide at least a title or isPinned value to update.");

        RuleFor(x => x.Title)
            .Must(t => !string.IsNullOrWhiteSpace(t))
            .When(x => x.Title is not null)
            .WithMessage("Title cannot be empty or whitespace.")
            .MaximumLength(200)
            .When(x => x.Title is not null)
            .WithMessage("Title cannot exceed 200 characters.");
    }
}
