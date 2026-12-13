using Application.Chat;
using Application.Chat.Commands.GetOrCreateDirectConversation;
using Application.Chat.Commands.SendMessage;
using Application.Chat.Queries.GetUserConversationIds;
using Application.Chat.Queries.GetUserConversations;
using Domain.Entities;
using Domain.Entities.Chat;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using NuGet.Packaging.Signing;
using System.Security.Claims;

namespace WebSiteEndpoint.Hubs
{
    [Authorize]
    public class SiteChatHub:Hub
    {
        private readonly IMediator _mediator;
        private readonly UserPresenceTracker _presenceTracker;
        private readonly UserManager<User>_userManager;
        public SiteChatHub(IMediator mediator,UserPresenceTracker presenceTracker,UserManager<User>userManager)
        {
            _mediator = mediator;
            _presenceTracker = presenceTracker;
            _userManager = userManager;
            
        }
        // همیشه از Claim بخون، نه از کلاینت
        private long UserId =>
            long.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public override async Task OnConnectedAsync()
        {
             
            var conversationId=await _mediator.Send(new GetUserConversationIdsQuery { UserId = UserId });

            foreach(var  id in conversationId)
            
                await Groups.AddToGroupAsync(Context.ConnectionId, id.ToString());
            _presenceTracker.Connect(UserId);
            await Clients.Groups(conversationId.Select(x => x.ToString()).ToList())
                .SendAsync("UserStatusChanged", UserId, true, null);

            await base.OnConnectedAsync();
            
          
           
        }
        public async Task SendMessage(Guid conversationId, string content)
        {
            var message = await _mediator.Send(new SendMessageCommand
            {
                Content = content,  
                ConversationId = conversationId,
                SenderId=UserId,
            });

            await Clients.Group(conversationId.ToString())
                .SendAsync("ReceiveMessage", message);
        }

        public async Task<Guid>StartDirectChat(long otherUserId)
        {
            var conversationId = await _mediator.Send(new GetOrCreateDirectConversionCommand
            {
                OtherUserId = otherUserId,
                UserId=UserId
            });
            await Groups.AddToGroupAsync(Context.ConnectionId, conversationId.ToString());

            await Clients.User(otherUserId.ToString())
                .SendAsync("ConversationCreated", conversationId);
            return conversationId;
        }

        public async Task JoinConversation(Guid conversationId)
        {
            var Ids =await _mediator.Send(new GetUserConversationIdsQuery
            {
                UserId = UserId,
            });
            if (!Ids.Contains(conversationId))
                throw new HubException("شما عضو این گفتگو نیستید.");
            await Groups.AddToGroupAsync(Context.ConnectionId, conversationId.ToString());
        }
        // استثناهای Handler/Validator را به HubException تبدیل می‌کند
        private static async Task<T> Execute<T>(Func<Task<T>> action)
        {
            try
            {
                return await action();
            }
            catch (ValidationException ex)
            {
                throw new HubException(ex.Errors.First().ErrorMessage);
            }
            catch (Exception ex) when (ex is InvalidOperationException
                                          or UnauthorizedAccessException)
            {
                throw new HubException(ex.Message);
            }
        }



        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = UserId;

            if (_presenceTracker.Disconnect(userId))
            {
                DateTimeOffset? now = DateTimeOffset.UtcNow;

                // ذخیره‌ی آخرین بازدید
                await _userManager.Users
                    .Where(u => u.Id == userId)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSeen, now));

                // خبر دادن به طرف‌های گفتگو
                var ids = await _mediator.Send(new GetUserConversationIdsQuery { UserId = userId });
                await Clients.Groups(ids.Select(x => x.ToString()).ToList())
                    .SendAsync("UserStatusChanged", userId, false, now);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
    
}
