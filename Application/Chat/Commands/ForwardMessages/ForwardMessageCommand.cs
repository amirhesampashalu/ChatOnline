using Application.Dto.ChatDto;
using MediatR;
using System;

namespace Application.Chat.Commands.ForwardMessages
{
    /// <summary>
    /// بازارسال یک یا چند پیام به یک یا چند مقصد.
    /// مقصد می‌تواند گفتگوی موجود (TargetConversationIds) و/یا کاربر باشد (TargetUserIds → گفتگوی خصوصی ساخته/باز می‌شود).
    /// UserId از هاب (کاربر جاری) پر می‌شود، نه از کلاینت.
    /// </summary>
    public class ForwardMessageCommand : IRequest<List<MessageDto>>
    {
        public long UserId { get; set; }                                        // فرستندهٔ بازارسال (از کلیم هاب)
        public Guid[] SourceMessageIds { get; set; } = Array.Empty<Guid>();     // پیام‌های مبدأ
        public Guid[] TargetConversationIds { get; set; } = Array.Empty<Guid>();// گفتگوهای مقصد
        public long[] TargetUserIds { get; set; } = Array.Empty<long>();        // کاربران مقصد (گفتگوی خصوصی)
        public bool HideSenderName { get; set; }                                // مثل تلگرام: نام فرستندهٔ اصلی پنهان شود
    }
}
