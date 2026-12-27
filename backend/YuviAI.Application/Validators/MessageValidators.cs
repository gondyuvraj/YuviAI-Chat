using FluentValidation;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Application.Validators;

public sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Message cannot be empty.")
            .MaximumLength(16000).WithMessage("Message cannot exceed 16,000 characters.");

        RuleFor(x => x.AttachmentIds)
            .Must(ids => ids is null || ids.Count <= 5)
            .WithMessage("You can attach up to 5 files per message.");
    }
}

public sealed class EditLastMessageRequestValidator : AbstractValidator<EditLastMessageRequest>
{
    public EditLastMessageRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Message cannot be empty.")
            .MaximumLength(16000).WithMessage("Message cannot exceed 16,000 characters.");
    }
}
