/* ============================================================
   Chatjs.js — لایه اتصال SignalR + HTTP برای ویو چت (Chat/Index)
   این فایل فقط «داده» را می‌گیرد/می‌فرستد؛ رندر در scriptindex.js انجام می‌شود.
   ============================================================ */
(function () {
    "use strict";

    if (typeof signalR === "undefined") {
        console.error("[Chat] کتابخانه signalR بارگذاری نشده است. فایل signalr.min.js را چک کنید.");
        return;
    }

    // مسیر هاب — باید با app.MapHub در Program.cs یکی باشد
    const HUB_URL = "/hubs/chat";

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(HUB_URL)
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000]) // تلاش مجدد پله‌ای
        .configureLogging(signalR.LogLevel.Information)
        .build();

    // ---------- شنونده‌ها (listeners) ----------
    const listeners = { message: [], conversationCreated: [], status: [] };
    const emit = (type, payload) => listeners[type].forEach(fn => {
        try { fn(payload); } catch (e) { console.error("[Chat] listener error:", e); }
    });

    // رویدادهای سرور
    connection.on("ReceiveMessage", msg => emit("message", msg));
    connection.on("ConversationCreated", id => emit("conversationCreated", id));

    // وضعیت اتصال
    connection.onreconnecting(err => emit("status", { state: "reconnecting", error: err }));
    connection.onreconnected(() => emit("status", { state: "connected" }));
    connection.onclose(err => { emit("status", { state: "disconnected", error: err }); scheduleReconnect(); });

    // ---------- شروع اتصال (با تلاش مجدد در صورت شکست اولیه) ----------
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

    // ---------- نوشتن (SignalR) ----------
    function requireConn() {
        if (connection.state !== signalR.HubConnectionState.Connected)
            throw new Error("اتصال به سرور برقرار نیست.");
    }

    async function sendMessage(conversationId, content) {
        requireConn();
        return connection.invoke("SendMessage", conversationId, content);
    }

    async function startDirectChat(otherUserId) {
        requireConn();
        return connection.invoke("StartDirectChat", otherUserId);
    }

    async function joinConversation(conversationId) {
        requireConn();
        return connection.invoke("JoinConversation", conversationId);
    }

    /* جستجوی کاربر بر اساس شماره موبایل یا نام کاربری (تطابق کامل) */
    async function searchUsers(term) {
        const q = new URLSearchParams({ term });
        const res = await fetch("/Chat/SearchUsers?" + q.toString(), { credentials: "same-origin" });
        if (!res.ok) throw new Error("جستجوی کاربر ناموفق بود (" + res.status + ")");
        return res.json();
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
        startDirectChat,
        joinConversation,
        searchUsers,
        onReceiveMessage(fn) { listeners.message.push(fn); },
        onConversationCreated(fn) { listeners.conversationCreated.push(fn); },
        onStatusChange(fn) { listeners.status.push(fn); },
        get state() { return connection.state; }
    };

    // شروع خودکار
    start();
})();
