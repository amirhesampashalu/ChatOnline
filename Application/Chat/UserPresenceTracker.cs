using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Chat
{
    public class UserPresenceTracker
    {
        // UserId → تعداد تب‌های باز
        private readonly Dictionary<long, int> _users = new();

        public void Connect(long id)
        {                                                                                                             
            lock (_users) _users[id] = _users.GetValueOrDefault(id) + 1;
        }

        // فقط وقتی آخرین تب بسته شد true برمی‌گرداند
        public bool Disconnect(long id)
        {
            lock (_users)
            {
                if (!_users.ContainsKey(id)) return false;
                if (--_users[id] > 0) return false;
                return _users.Remove(id);
            }
        }

        public bool IsOnline(long id)
        {
            lock (_users) return _users.ContainsKey(id);
        }
    }
}
