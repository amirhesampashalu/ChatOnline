using Application.Chat.Commands.GetOrCreateDirectConversation;
using Application.Chat.Commands.SendMessage;
using Application.Chat.Queries.GetUserConversationIds;
using Application.Chat.Queries.GetUserConversations;
using Domain.Entities.Chat;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NuGet.Packaging.Signing;
using System.Security.Claims;

namespace WebSiteEndpoint.Hubs
{
    [Authorize]
    public class SiteChatHub:Hub
    {
        private readonly IMediator _mediator;
        public SiteChatHub(IMediator mediator)
        {
            _mediator = mediator;
            
        }
        // همیشه از Claim بخون، نه از کلاینت
        private long UserId =>
            long.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public override async Task OnConnectedAsync()
        {
             
            var conversationId=await _mediator.Send(new GetUserConversationIdsQuery { UserId = UserId });

            foreach(var  id in conversationId)
            
                await Groups.AddToGroupAsync(Context.ConnectionId, id.ToString());
                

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



        public override Task OnDisconnectedAsync(Exception? exception)
        {
            return base.OnDisconnectedAsync(exception);
        }
    }
}
