using Application.Chat.Commands.SendMessage;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Validator.ChatValidation
{
    public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
    {

        public SendMessageCommandValidator()
        {
            RuleFor(x => x.Content)
                .NotEmpty().WithMessage("متن پیام خالی است")
                .MaximumLength(4000).WithMessage("متن پیام بیش از حد طولانی است");

            RuleFor(x => x.ConversationId).NotEmpty();
            RuleFor(x => x.SenderId).GreaterThan(0);
        }
    }
}
