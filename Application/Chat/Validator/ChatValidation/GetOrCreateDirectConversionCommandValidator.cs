using Application.Chat.Commands.GetOrCreateDirectConversation;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Validator.ChatValidation
{
    public class GetOrCreateDirectConversionCommandValidator:AbstractValidator<GetOrCreateDirectConversionCommand>
    {
        public GetOrCreateDirectConversionCommandValidator()
        {

            RuleFor(x => x.OtherUserId).GreaterThan(0);

            RuleFor(x => x)
                .Must(x => x.UserId != x.OtherUserId)
                .WithMessage("نمی‌توانید با خودتان چت بسازید.");
        }
    }
}
