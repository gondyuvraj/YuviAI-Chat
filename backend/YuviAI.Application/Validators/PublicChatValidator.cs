using FluentValidation;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Application.Validators;

public sealed class PublicChatRequestValidator : AbstractValidator<PublicChatRequest>
{
    public PublicChatRequestValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Message cannot be empty.")
            .MaximumLength(4000).WithMessage("Guest messages are limited to 4,000 characters.");

        RuleFor(x => x.History)
            .Must(h => h is null || h.Count <= 6)
            .WithMessage("Guest conversations include up to 6 previous messages. Sign in for longer memory.");

        RuleForEach(x => x.History).ChildRules(turn =>
        {
            turn.RuleFor(t => t.Role)
                .Must(r => string.Equals(r, "user", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(r, "assistant", StringComparison.OrdinalIgnoreCase))
                .WithMessage("History role must be 'user' or 'assistant'.");

            turn.RuleFor(t => t.Content)
                .NotEmpty()
                .MaximumLength(4000);
        });
    }
}
