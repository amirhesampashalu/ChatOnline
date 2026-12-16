using Domain.Entities.Chat;

namespace Application.Chat
{
    public class ConversationPermissions
    {
        // گروه و کانال: فقط Admin و Owner
        public static bool CanSend(ConversationType type, ParticipantRole role)
        {
            if (type == ConversationType.Direct)
                return true;

            return role == ParticipantRole.Admin || role == ParticipantRole.Owner;
        }

        // پین برای همه: در چت خصوصی هر دو طرف، در گروه/کانال فقط Admin و Owner
        public static bool CanPin(ConversationType type, ParticipantRole role)
        {
            if (type == ConversationType.Direct)
                return true;

            return role == ParticipantRole.Admin || role == ParticipantRole.Owner;
        }
    }
}