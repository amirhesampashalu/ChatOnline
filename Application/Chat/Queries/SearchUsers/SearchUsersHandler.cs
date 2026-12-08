using Application.Dto.ChatDto;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Queries.SearchUsers
{
    public class SearchUsersHandler : IRequestHandler<SearchUsersQuery, List<UserSearchDto>>
    {
        private readonly UserManager<User> _userManager;
        public SearchUsersHandler(UserManager<User> userManager) => _userManager = userManager;
        public async Task<List<UserSearchDto>> Handle(SearchUsersQuery request, CancellationToken ct)
        {
            var term = request.Term.Trim();
            return await _userManager.Users
                .AsNoTracking()
                .Where(u => u.Id != request.CurrentUserId &&
                            ((u.PhoneNumber != null && u.PhoneNumber.Contains(term)) ||
                             (u.UserName != null && u.UserName.Contains(term))))   // تطابق جزئی (شماره/نام کاربری)
                .Select(u => new UserSearchDto
                {
                    Id = u.Id,
                    Name = (u.FirstName + " " + u.LastName).Trim()
                })
                .Take(5)
                .ToListAsync(ct);
        }
    }
    
}
