using Application.Chat.Queries.GetMessages;
using Application.Chat.Queries.GetUserConversations;
using Application.Chat.Queries.SearchUsers;
using Application.Dto.ChatDto;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace WebSiteEndpoint.Controllers
{
    public class ChatController : Controller
    {
        private readonly IMediator _mediator;
        public ChatController(IMediator mediator)
        {
          _mediator = mediator;  

        }
        private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult>Conversations()
        {
            var list = await _mediator.Send(new GetUserConversationsQuery
            {
                UserId = UserId
            });
            return Json(list);
        }

        [HttpGet]
        public async Task<IActionResult> SearchUsers(string term)
{
            try
            {
                var list = await _mediator.Send(new SearchUsersQuery
                {
                    CurrentUserId = UserId,
                    Term = term ?? string.Empty
                });
                return Json(list);
            }
            catch (ValidationException)
            {
                return Json(Array.Empty<UserSearchDto>());
            }
        }

        [HttpGet]
        public async Task<IActionResult>Message(Guid conversationId, DateTime? before, int pageSize = 30)
        {
            try
            {
                var message = await _mediator.Send(new GetMessageQuery
                {
                     ConversationId = conversationId,
                     Before = before,
                     UserId= UserId,
                     PageSize= pageSize
                });
                return Json(message);

            }
            catch (UnauthorizedAccessException)
            {

                return Forbid();
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Errors.Select(e => e.ErrorMessage));
            }

        }

    }
}
