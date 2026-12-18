﻿﻿﻿﻿﻿using Domain.Entities.Chat;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dto.ChatDto
{

    public class ConversationDto
    {
        public Guid Id { get; set; }
        public ConversationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public ParticipantRole participantRole { get; set; }
        public int MemberCount { get; set; }
        public long OtherUserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PinnedMessageDto> PinnedMessages { get; set; } = new();
        public string? LastMessageContent { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public long? LastMessageSenderId { get; set; }
    }
}
