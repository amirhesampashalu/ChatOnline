document.addEventListener('DOMContentLoaded', () => {
    const appContainer = document.getElementById('appContainer');
    const chatList = document.getElementById('chatList');
    const openDrawer = document.getElementById('openDrawer');
    const sideDrawer = document.getElementById('sideDrawer');
    const messagesContainer = document.getElementById('messagesContainer');
    const msgMenu = document.getElementById('msgMenu');
    const darkModeToggle = document.getElementById('darkModeToggle');
    const backToSidebar = document.getElementById('backToSidebar');
    const toggleRightPanel = document.getElementById('toggleRightPanel');
    const rightPanel = document.getElementById('rightPanel');
    const closeRightPanel = document.getElementById('closeRightPanel');
    
    // UI Elements for Current Chat
    const currentChatAvatar = document.getElementById('currentChatAvatar');
    const currentChatName = document.getElementById('currentChatName');
    const currentChatStatus = document.getElementById('currentChatStatus');
    const rightPanelAvatar = document.getElementById('rightPanelAvatar');
    const rightPanelName = document.getElementById('rightPanelName');
    const rightPanelUsername = document.getElementById('rightPanelUsername');

    // Sample Data
    const chats = [
        { id: 1, name: 'Programming Channel', type: 'channel', lastMsg: 'New tutorial uploaded', time: '12:00 PM', avatar: 'P', color: '#8e44ad', username: '@programming_hub', status: '46,629 subscribers' },
        { id: 2, name: 'Friends Group', type: 'group', lastMsg: 'Mohammad: Where should we go tomorrow?', time: '11:45 AM', avatar: 'F', color: '#27ae60', username: '@friends_group', status: '12 members' },
        { id: 3, name: 'Ali Mohammadi', type: 'personal', lastMsg: 'Hi, how are you?', time: '10:30 AM', avatar: 'A', color: '#f39c12', username: '@ali_mohammadi', status: 'online' },
        { id: 4, name: 'Sara Rezaei', type: 'personal', lastMsg: 'Thanks for the file', time: 'Yesterday', avatar: 'S', color: '#e74c3c', username: '@sara_rez', status: 'last seen 2 hours ago' },
        { id: 5, name: 'News Channel', type: 'channel', lastMsg: 'Important headline of the day', time: 'Yesterday', avatar: 'N', color: '#2980b9', username: '@daily_news', status: '1.2M subscribers' }
    ];

    let currentActiveChatId = 3;

    // Populate Chat List
    function renderChatList() {
        chatList.innerHTML = '';
        chats.forEach(chat => {
            const item = document.createElement('div');
            item.className = `chat-item ${chat.id === currentActiveChatId ? 'active' : ''}`;
            item.innerHTML = `
                <div class="avatar" style="background-color: ${chat.color}">${chat.avatar}</div>
                <div class="chat-info">
                    <div class="chat-top">
                        <span class="chat-name">${chat.name}</span>
                        <span class="chat-time">${chat.time}</span>
                    </div>
                    <div class="chat-last-msg">${chat.lastMsg}</div>
                </div>
            `;
            item.onclick = () => switchChat(chat.id);
            chatList.appendChild(item);
        });
    }

    // Switch Chat Logic
    function switchChat(id) {
        currentActiveChatId = id;
        const chat = chats.find(c => c.id === id);
        
        // Update UI
        currentChatName.innerText = chat.name;
        currentChatAvatar.innerText = chat.avatar;
        currentChatAvatar.style.backgroundColor = chat.color;
        currentChatStatus.innerText = chat.status;
        
        // Update Right Panel
        rightPanelName.innerText = chat.name;
        rightPanelAvatar.innerText = chat.avatar;
        rightPanelAvatar.style.backgroundColor = chat.color;
        rightPanelUsername.innerText = chat.username;

        // Clear and load messages (simulated)
        messagesContainer.innerHTML = `
            <div class="message in">Hello! Welcome to ${chat.name}</div>
            <div class="message out">Hi there! Thanks.<div class="msg-meta">10:32 AM <i class="fas fa-check-double"></i></div></div>
        `;

        renderChatList();

        // For mobile: open chat area
        if (window.innerWidth <= 768) {
            appContainer.classList.add('chat-open');
        }
    }

    // Drawer Toggle
    openDrawer.onclick = (e) => {
        e.stopPropagation();
        sideDrawer.classList.add('open');
    };

    document.onclick = (e) => {
        if (!sideDrawer.contains(e.target) && !openDrawer.contains(e.target)) {
            sideDrawer.classList.remove('open');
        }
        msgMenu.style.display = 'none';
    };

    // Dark Mode Toggle
    darkModeToggle.onchange = () => {
        if (darkModeToggle.checked) {
            document.documentElement.setAttribute('data-theme', 'dark');
            localStorage.setItem('theme', 'dark');
        } else {
            document.documentElement.setAttribute('data-theme', 'light');
            localStorage.setItem('theme', 'light');
        }
    };

    // Load saved theme
    const savedTheme = localStorage.getItem('theme');
    if (savedTheme === 'dark') {
        darkModeToggle.checked = true;
        document.documentElement.setAttribute('data-theme', 'dark');
    }

    // Mobile Navigation
    backToSidebar.onclick = () => {
        appContainer.classList.remove('chat-open');
    };

    // Right Panel Toggle
    toggleRightPanel.onclick = () => {
        rightPanel.classList.toggle('open');
    };

    closeRightPanel.onclick = () => {
        rightPanel.classList.remove('open');
    };

    // Right-click Context Menu
    messagesContainer.oncontextmenu = (e) => {
        const msg = e.target.closest('.message');
        if (msg) {
            e.preventDefault();
            msgMenu.style.display = 'block';
            msgMenu.style.left = e.pageX + 'px';
            msgMenu.style.top = e.pageY + 'px';
            
            // Adjust position
            const menuRect = msgMenu.getBoundingClientRect();
            if (menuRect.right > window.innerWidth) msgMenu.style.left = (e.pageX - menuRect.width) + 'px';
            if (menuRect.bottom > window.innerHeight) msgMenu.style.top = (e.pageY - menuRect.height) + 'px';
        }
    };

    // Sending Messages
    const messageInput = document.getElementById('messageInput');
    const sendMessageBtn = document.getElementById('sendMessageBtn');
    const sendIcon = sendMessageBtn.querySelector('i');

    messageInput.oninput = () => {
        if (messageInput.value.trim()) {
            sendIcon.className = 'fas fa-paper-plane';
        } else {
            sendIcon.className = 'fas fa-microphone';
        }
    };

    sendMessageBtn.onclick = () => {
        const text = messageInput.value.trim();
        if (text) {
            const now = new Date();
            const time = now.getHours() + ':' + now.getMinutes().toString().padStart(2, '0');
            
            const msgDiv = document.createElement('div');
            msgDiv.className = 'message out';
            msgDiv.innerHTML = `${text}<div class="msg-meta">${time} <i class="fas fa-check"></i></div>`;
            messagesContainer.appendChild(msgDiv);
            messageInput.value = '';
            sendIcon.className = 'fas fa-microphone';
            messagesContainer.scrollTop = messagesContainer.scrollHeight;
        }
    };

    messageInput.onkeypress = (e) => {
        if (e.key === 'Enter') sendMessageBtn.click();
    };

    // Initial render
    renderChatList();
    switchChat(currentActiveChatId);
});

document.addEventListener('DOMContentLoaded', function () {

    const phone = document.getElementById('PhoneNumber');
    const form = document.getElementById('loginForm');

    if (!phone || !form) return;

    // تبدیل اعداد فارسی و عربی به انگلیسی
    function convertToEnglishNumbers(value) {

        const persian = '۰۱۲۳۴۵۶۷۸۹';
        const arabic = '٠١٢٣٤٥٦٧٨٩';

        return value
            .replace(/[۰-۹]/g, d => persian.indexOf(d))
            .replace(/[٠-٩]/g, d => arabic.indexOf(d));
    }

    // پاکسازی شماره موبایل
    function normalizePhone(value) {

        value = convertToEnglishNumbers(value);

        value = value.replace(/\D/g, '');

        // حذف کد کشور
        if (value.startsWith('0098')) {
            value = value.substring(4);
        }
        else if (value.startsWith('98')) {
            value = value.substring(2);
        }

        // حذف صفر ابتدایی
        value = value.replace(/^0+/, '');

        return value.slice(0, 10);
    }

    phone.addEventListener('input', function () {

        const start = this.selectionStart;

        this.value = normalizePhone(this.value);

        this.setCustomValidity('');

    });

    // اعتبارسنجی قبل از ارسال فرم
    form.addEventListener('submit', function (e) {

        phone.value = normalizePhone(phone.value);

        if (!/^9\d{9}$/.test(phone.value)) {

            e.preventDefault();

            phone.setCustomValidity(
                'شماره موبایل باید ۱۰ رقم و با ۹ شروع شود'
            );

            phone.reportValidity();

            phone.focus();

            return false;
        }

        phone.setCustomValidity('');

    });

});
document.getElementById('loginForm').addEventListener('submit', function (e) {
    e.preventDefault();
    const phone = document.getElementById('phone').value;
    if (phone.length >= 10) {
        window.location.href = 'otp.html';
    }
});

const inputs = document.querySelectorAll('.otp-box');
const verifyBtn = document.getElementById('verifyBtn');

inputs.forEach((input, index) => {
    input.addEventListener('input', (e) => {
        const value = e.target.value;
        if (value) {
            // انیمیشن سبز شدن با کلاس filled
            input.classList.add('filled');

            // انتقال به باکس بعدی
            if (index < inputs.length - 1) {
                inputs[index + 1].focus();
            }
        } else {
            input.classList.remove('filled');
        }
        checkComplete();
    });

    input.addEventListener('keydown', (e) => {
        if (e.key === 'Backspace' && !input.value && index > 0) {
            inputs[index - 1].focus();
            inputs[index - 1].classList.remove('filled');
        }
    });
});
ظ
function checkComplete() {
    const isComplete = Array.from(inputs).every(input => input.value);
    if (isComplete) {
        verifyBtn.disabled = false;
        // انتقال خودکار بعد از تکمیل
        setTimeout(() => {
            window.location.href = 'setup-profile.html';
        }, 600);
    } else {
        verifyBtn.disabled = true;
    }
}

// اتوفوکوس روی خانه اول
window.onload = () => inputs[0].focus();