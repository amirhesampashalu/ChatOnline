using Application.Chat.Queries.GetMessages;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Validator.ChatValidation
{
    public class GetMessageQueryValidator:AbstractValidator<GetMessageQuery>
    {
        public GetMessageQueryValidator()
        {

            RuleFor(x => x.ConversationId).NotEmpty();
            RuleFor(x => x.UserId).GreaterThan(0);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        }
    }
}
