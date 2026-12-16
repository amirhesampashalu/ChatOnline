using Application.Chat.Commands.DeleteMessages;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Validator.ChatValidation
{
    public class DeleteMessagesValidator:AbstractValidator<DeleteMessagesCommand>
    {
        public DeleteMessagesValidator()
        {
            RuleFor(x => x.ConversationId).NotEmpty();
            RuleFor(x => x.MessageIds)
                .NotEmpty()
                .Must(ids => ids.Count <= 100)
                .WithMessage("حداکثر ۱۰۰ پیام در هر بار قابل حذف است.");  
        }
    }
}
