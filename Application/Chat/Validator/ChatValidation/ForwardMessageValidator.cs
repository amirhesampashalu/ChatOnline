using Application.Chat.Commands.ForwardMessages;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Validator.ChatValidation
{
    public class ForwardMessageValidator:AbstractValidator<ForwardMessageCommand>
    {
        public ForwardMessageValidator()
        {
            RuleFor(x => x.UserId).GreaterThan(0);

            RuleFor(x => x.SourceMessageIds)
                .NotEmpty().WithMessage("پیامی انتخاب نشده است.")
                .Must(x => x.Length <= 50).WithMessage("حداکثر ۵۰ پیام در هر بار.");

            RuleFor(x => x)
                .Must(x => x.TargetConversationIds.Length + x.TargetUserIds.Length > 0)
                .WithMessage("مقصدی انتخاب نشده است.");

            RuleFor(x => x)
                .Must(x => x.TargetConversationIds.Length + x.TargetUserIds.Length <= 10)
                .WithMessage("حداکثر ۱۰ مقصد مجاز است.");
        }
    }
}
