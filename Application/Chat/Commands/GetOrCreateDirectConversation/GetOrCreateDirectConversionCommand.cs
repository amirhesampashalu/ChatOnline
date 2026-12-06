using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat.Commands.GetOrCreateDirectConversation
{
    public class GetOrCreateDirectConversionCommand:IRequest<Guid>
    {
        public long UserId { get; set; }        // کاربر فعلی، از Hub پر می‌شود
        public long OtherUserId { get; set; }   // طرف مقابل
    }
}
