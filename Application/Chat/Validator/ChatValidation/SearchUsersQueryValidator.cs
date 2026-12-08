using Application.Chat.Queries.SearchUsers;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Validator.ChatValidation
{
    public class SearchUsersQueryValidator:AbstractValidator<SearchUsersQuery>
    {
        public SearchUsersQueryValidator()
        {
            RuleFor(x => x.Term).NotEmpty().MinimumLength(5).MaximumLength(20);
        }

    }
}
