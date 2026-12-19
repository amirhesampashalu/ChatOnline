using Application.Chat;
using Application.Chat.Commands.DeleteMessages;
using Application.Chat.Commands.EditMessages;
using Application.Chat.Commands.ForwardMessages;
using Application.Chat.Commands.GetOrCreateDirectConversation;
using Application.Chat.Commands.PinMessages;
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
        public async Task SendMessage(Guid conversationId, string content, Guid? replyToMessageId = null)
        {
            var message = await _mediator.Send(new SendMessageCommand
            {
                Content = content,  
                ConversationId = conversationId,
                SenderId=UserId,
                ReplyToMessageId= replyToMessageId
            });

     
            await Clients.Group(conversationId.ToString())
                .SendAsync("ReceiveMessage", message);
        }


      public async Task pinMessage(Guid conversationId,Guid MessageId,bool pin,bool forEveryone)
        {
            var result =await _mediator.Send(new PinMessageCommand
            {
                ConversationId= conversationId,
                ForEveryone= forEveryone,
                MessageId= MessageId,
                Pin= pin,
                UserId=UserId,
            });
            if (!result.Changed) return;

            if (result.Shared)
                await Clients.Groups(conversationId.ToString()).SendAsync("PinChanged", result);
            await Clients.User(UserId.ToString()).SendAsync("PinChanged", result);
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
        public async Task<DeleteMessagesResult> DeleteMessage(Guid conversationId, List<Guid> messageId, bool forEveryone)   
        {
        var result = await _mediator.Send(new DeleteMessagesCommand
         {
            ConversationId = conversationId,
            MessageIds = messageId,
            DeleteForEveryone = forEveryone,
            UserId = UserId
         });

            if (result.DeletedIds.Count > 0)
            {
                var target = forEveryone
                    ? Clients.Group(conversationId.ToString())
                    : Clients.User(UserId.ToString());

                await target.SendAsync("MessageDeleted", new
                {
                    conversationId,
                    messageIds = result.DeletedIds
                });
            }

            return result;
        }

        public async Task EditMessage(Guid messageId, string newContent)
        {
            var userId = Context.UserIdentifier ?? throw new HubException("ابتدا وارد شوید.");

            var result=await _mediator.Send(new EditMessageCommand
            {
                MessageId = messageId,
                Content = newContent,
                UserId = UserId.ToString()
            });
            if (result == null)
                throw new HubException("ویرایش پیام با شکست مواجه شد.");
            await Clients.Group(result.ConversationId.ToString()).SendAsync("MessageEdited", result);
        }

        // بازارسال پیام(ها) به گفتگوی دیگر؛ hideSenderName = پنهانکردن نام فرستندهٔ اصلی (مثل تلگرام)
        public async Task ForwardMessage(Guid[] sourceMessageIds, Guid[] targetConversationIds, long[] targetUserIds, bool hideSenderName)
        {
            var results = await Execute(() => _mediator.Send(new ForwardMessageCommand
            {
                UserId = UserId,
                SourceMessageIds = sourceMessageIds ?? Array.Empty<Guid>(),
                TargetConversationIds = targetConversationIds ?? Array.Empty<Guid>(),
                TargetUserIds = targetUserIds ?? Array.Empty<long>(),
                HideSenderName = hideSenderName
            }));

            // پیام‌های ساخته‌شده را بر اساس گفتگوی مقصد دسته و به همان گروه بفرست
            foreach (var group in results.GroupBy(r => r.ConversationId))
                await Clients.Group(group.Key.ToString())
                    .SendAsync("ReceiveMessages", group.ToList());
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
