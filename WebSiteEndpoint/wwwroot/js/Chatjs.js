/* ============================================================
   Chatjs.js — لایه اتصال SignalR + HTTP برای ویو چت (Chat/Index)
   ============================================================ */
(function () {
    "use strict";

    if (typeof signalR === "undefined") {
        console.error("[Chat] کتابخانه signalR بارگذاری نشده است. فایل signalr.min.js را چک کنید.");
        return;
    }

    // باید با app.MapHub در Program.cs یکی باشد
    const HUB_URL = "/hubs/chat";

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(HUB_URL)
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
        .configureLogging(signalR.LogLevel.Information)
        .build();

    // ---------- شنونده‌ها ----------
    const listeners = {
        message: [],
        conversationCreated: [],
        status: [],
        userStatus: [],
        pinChanged: [],
        messageDeleted: [],
        messageEdited: []
    };
    const emit = (type, payload) => listeners[type].forEach(fn => {
        try { fn(payload); } catch (e) { console.error("[Chat] listener error:", e); }
    });

    // رویدادهای سرور
    connection.on("ReceiveMessage", msg => emit("message", msg));
    // بازارسال چندتایی: فهرستی از پیامها یکجا میرسد
    connection.on("ReceiveMessages", list => (list || []).forEach(msg => emit("message", msg)));
    connection.on("ConversationCreated", id => emit("conversationCreated", id));
    connection.on("UserStatusChanged", (userId, online, lastSeen) =>
        emit("userStatus", { userId, online, lastSeen }));
    // تغییر سنجاق (برای همه یا فقط برای خود کاربر)
    connection.on("PinChanged", result => emit("pinChanged", result));
    // حذف پیام (برای همه یا فقط برای خود کاربر)
    connection.on("MessageDeleted", data => emit("messageDeleted", data));

    // وضعیت اتصال
    connection.onreconnecting(err => emit("status", { state: "reconnecting", error: err }));
    connection.onreconnected(() => emit("status", { state: "connected" }));
    connection.onclose(err => { emit("status", { state: "disconnected", error: err }); scheduleReconnect(); });
    connection.on("MessageEdited", data => emit("messageEdited", data));

    // ---------- شروع اتصال ----------
    let reconnectTimer = null;
    function scheduleReconnect() {
        if (reconnectTimer) return;
        reconnectTimer = setTimeout(() => { reconnectTimer = null; start(); }, 5000);
    }

    let readyResolve;
    const ready = new Promise(res => { readyResolve = res; });

    async function start() {
        try {
            await connection.start();
            emit("status", { state: "connected" });
            readyResolve(true);
            return true;
        } catch (err) {
            console.error("[Chat] اتصال برقرار نشد:", err);
            emit("status", { state: "disconnected", error: err });
            scheduleReconnect();
            return false;
        }
    }

    // ---------- خواندن داده (HTTP) ----------
    async function getConversations() {
        const res = await fetch("/Chat/Conversations", { credentials: "same-origin" });
        if (!res.ok) throw new Error("خطا در دریافت گفتگوها (" + res.status + ")");
        return res.json();
    }

    async function getMessages(conversationId, before, pageSize) {
        const q = new URLSearchParams({ conversationId });
        if (before) q.set("before", before);
        if (pageSize) q.set("pageSize", pageSize);
        const res = await fetch("/Chat/Message?" + q.toString(), { credentials: "same-origin" });
        if (!res.ok) throw new Error("خطا در دریافت پیام‌ها (" + res.status + ")");
        return res.json();
    }

    async function searchUsers(term) {
        const q = new URLSearchParams({ term });
        const res = await fetch("/Chat/SearchUsers?" + q.toString(), { credentials: "same-origin" });
        if (!res.ok) throw new Error("جستجوی کاربر ناموفق بود (" + res.status + ")");
        return res.json();
    }

    // ---------- نوشتن (SignalR) ----------
    function requireConn() {
        if (connection.state !== signalR.HubConnectionState.Connected)
            throw new Error("اتصال به سرور برقرار نیست.");
    }

    async function sendMessage(conversationId, content, replyToMessageId) {
        requireConn();
        return connection.invoke("SendMessage", conversationId, content, replyToMessageId || null);
    }

    // pin = true سنجاق، false برداشتن؛ forEveryone = true برای همه، false فقط برای خود کاربر
    async function pinMessage(conversationId, messageId, pin, forEveryone) {
        requireConn();
        return connection.invoke("PinMessage", conversationId, messageId, !!pin, !!forEveryone);
    }

    // messageIds می‌تواند یک شناسه یا آرایه‌ای از شناسه‌ها باشد
    async function deleteMessages(conversationId, messageIds, forEveryone) {
        requireConn();
        const ids = Array.isArray(messageIds) ? messageIds : [messageIds];
        return connection.invoke("DeleteMessage", conversationId, ids, !!forEveryone);
    }
    async function editMessage(messageId, content) {
        requireConn();
        return connection.invoke("EditMessage", messageId, content);
    }

    // بازارسال: fromConversationId → toConversationId؛ hideSenderName مثل تلگرام نام فرستندهٔ اصلی را پنهان میکند
    async function forwardMessages(sourceMessageIds, targetConversationIds, targetUserIds, hideSenderName) {
        requireConn();
        const src = Array.isArray(sourceMessageIds) ? sourceMessageIds : (sourceMessageIds ? [sourceMessageIds] : []);
        const convs = Array.isArray(targetConversationIds) ? targetConversationIds : (targetConversationIds ? [targetConversationIds] : []);
        const users = Array.isArray(targetUserIds) ? targetUserIds : (targetUserIds ? [targetUserIds] : []);
        return connection.invoke("ForwardMessage", src, convs, users, !!hideSenderName);
    }

    async function startDirectChat(otherUserId) {
        requireConn();
        return connection.invoke("StartDirectChat", otherUserId);
    }

    async function joinConversation(conversationId) {
        requireConn();
        return connection.invoke("JoinConversation", conversationId);
    }

    // ---------- API عمومی ----------
    window.Chat = {
        connection,
        hubUrl: HUB_URL,
        ready,
        start,
        getConversations,
        getMessages,
        sendMessage,
        pinMessage,
        deleteMessages,
        startDirectChat,
        joinConversation,
        searchUsers,
        editMessage,
        forwardMessages,
        onReceiveMessage(fn) { listeners.message.push(fn); },
        onConversationCreated(fn) { listeners.conversationCreated.push(fn); },
        onStatusChange(fn) { listeners.status.push(fn); },
        onUserStatusChanged(fn) { listeners.userStatus.push(fn); },
        onPinChanged(fn) { listeners.pinChanged.push(fn); },
        onMessageDeleted(fn) { listeners.messageDeleted.push(fn); },
        onMessageEdited(fn) { listeners.messageEdited.push(fn); },
        get state() { return connection.state; }
    };

    start();
})();