﻿﻿﻿﻿﻿﻿﻿window.addEventListener("error", e => { try { toast("خطا: " + e.message) } catch (_) { alert("خطا: " + e.message) } });
const $ = s => document.querySelector(s);
const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const app = $('#app'), msgsEl = $('#msgs'), txt = $('#txt'), ctx = $('#ctx');
const mm = $('#mainMenu'), sm = $('#sMenu');
const EMO = ['❤️', '👍', '👎', '🔥', '🥰', '👏'];
let uid = 100, cur = 0, selecting = false, sel = new Set(), replyTo = null, editing = null, ctxId = null, pending = [], searchMode = false;
const nowT = () => { const d = new Date(); return d.getHours() + ':' + String(d.getMinutes()).padStart(2, '0') };
const M = (who, text, time, x) => Object.assign({ id: ++uid, who, text, time, reacts: [] }, x);
const D = t => ({ day: t });
/* گفتگوها از سرور (SignalR/HTTP) بارگذاری می‌شوند */
let chats = [];
const PALETTE = ['#7b8fa1', '#3dc6b0', '#4caf73', '#f6a43c', '#4aa8f0', '#f0615c', '#a07be0'];
const TYPE_NAME = ['user', 'group', 'channel']; // Direct=0, Group=1, Channel=2
const currentUserId = Number(window.ChatCurrentUserId || 0);
const colorFor = s => { let h = 0; const str = String(s); for (let i = 0; i < str.length; i++) h = (h * 31 + str.charCodeAt(i)) >>> 0; return PALETTE[h % PALETTE.length] };
const timeOf = iso => { const d = new Date(iso); return isNaN(d) ? '' : d.getHours() + ':' + String(d.getMinutes()).padStart(2, '0') };
/* نگاشت ConversationDto سرور → شیء چت رابط کاربری */
function mapConversation(d) {
    const t = TYPE_NAME[d.type] || 'user';
    const name = d.title || (t === 'user' ? 'گفتگوی خصوصی' : (t === 'channel' ? 'کانال بدون نام' : 'گروه بدون نام'));
    const pins = (d.pinnedMessages || []).map(p => ({ sid: p.id, text: p.content, shared: p.isShared })); // [pin]
    /* آخرین پیام و زمان آن (از سرور) برای نمایش در لیست قبل از ورود به چت */
    const lm = d.lastMessageContent || '';
    const lt = d.lastMessageAt ? timeOf(d.lastMessageAt) : '';
    return {
        sid: d.id, t, role: d.participantRole, count: d.memberCount, n: name, c: colorFor(d.id), a: [...name][0].toUpperCase(), b: 0, muted: false, loaded: false,
        pins, pinIdx: Math.max(0, pins.length - 1),                                    // [pin]
        peerId: d.otherUserId, online: d.isOnline, lastSeen: d.lastSeen,               // وضعیت آنلاین
        lastMsg: lm, lastTime: lt,                                                     // آخرین پیام لیست
        lastMsgSenderId: d.lastMessageSenderId,                                        // فرستندهٔ آخرین پیام
        msgs: lm ? [{ id: ++uid, who: (d.lastMessageSenderId === currentUserId) ? 'out' : 'in', text: lm, time: lt, reacts: [] }] : []  // نمایش فوری بدون ورود به چت
    };
}
/* نگاشت MessageDto سرور → شیء پیام رابط کاربری */
function mapMessage(d) {
    return {
        id: ++uid, sid: d.id, who: d.senderId === currentUserId ? 'out' : 'in',
        senderId: d.senderId, senderName: d.senderName,                                // [reply]
        text: d.content, time: timeOf(d.createdAt), reacts: [],
        replyTo: d.replyTo ? {                                                         // [reply]
            sid: d.replyTo.id,
            text: d.replyTo.content,
            senderId: d.replyTo.senderId,
            senderName: d.replyTo.senderName
        } : null,
        edited: !!d.editedAt,
        // بازارسال: فرستندهٔ اصلی (null یعنی نام پنهان شده)
        fwdFrom: d.forwardedFromName ? { id: d.forwardedFromUserId, name: d.forwardedFromName } : (d.forwardedFromUserId ? { id: d.forwardedFromUserId, name: '' } : null)
    };
}
const msgs = () => chats[cur] ? chats[cur].msgs : [];
const find = id => msgs().find(m => m.id === id);
const real = a => a.filter(m => m.id);
function toast(t) { const e = $('#toast'); e.textContent = t; e.classList.add('on'); clearTimeout(toast.t); toast.t = setTimeout(() => e.classList.remove('on'), 1800) }

/* ---------- rendering ---------- */
/* لیست گفتگوها را از آرایه chats می‌سازد */
function renderList() {
    if (searchMode) return; // در حال نمایش نتایج جستجوی کاربر هستیم
    const f = ($('#q').value || '').trim();
    const box = $('#items');
    box.innerHTML = '';
    chats.forEach((c, i) => {
        const el = makeItem(c, i);
        const l = real(c.msgs).pop() || { text: c.lastMsg || '', time: c.lastTime || '', who: (c.lastMsgSenderId === currentUserId) ? 'out' : 'in' };
        el.querySelector('.time').textContent = l.time || '';
        el.querySelector('.sub').textContent = (l.who === 'out' && l.text ? 'شما: ' : '') + (l.text || '');
        el.classList.toggle('active', i === cur);
        if (c.b) {
            const b = document.createElement('span');
            b.className = 'badge' + (c.muted ? ' muted' : '');
            b.textContent = c.b;
            el.querySelectorAll('.row')[1].appendChild(b);
        }
        if (f) el.hidden = ![c.n, c.link, c.desc].filter(Boolean).join(' ').includes(f);
        box.appendChild(el);
    });
}
function makeItem(c, i) {
    const el = document.createElement('div');
    el.className = 'item'; el.dataset.i = i; el.tabIndex = 0;
    el.innerHTML = `<div class="av" style="background:${c.c}">${esc(c.a)}</div><div class="meta"><div class="row"><span class="name">${esc(c.n)}</span><span class="time"></span></div><div class="row"><span class="sub"></span></div></div>`;
    el.classList.toggle('online', c.t === 'user' && !!c.online);                       // نقطه‌ی سبز آنلاین
    return el;
}
/* نوار سنجاق بالای چت [pin] */
function renderPinBar() {
    const c = chats[cur];
    const pins = (c && c.pins) || [];
    const p = pins[c ? c.pinIdx : 0];
    $('#pinbar').classList.toggle('on', !!p);
    if (p) $('#pinTxt').textContent = (pins.length > 1 ? `(${c.pinIdx + 1}/${pins.length}) ` : '') + p.text;
}
function renderMsgs(bottom) {
    if (!chats[cur]) { msgsEl.innerHTML = ''; return }
    const prev = msgsEl.scrollTop;
    const pins = chats[cur].pins || [];
    msgsEl.innerHTML = msgs().map(m => {
        if (m.day) return `<div class="day">${m.day}</div>`;
        const r = m.reply && find(m.reply);
        /* نقل‌قول: ریپلای واقعی سرور یا ریپلای محلی (دمو) [reply] */
        let quote = '';
        if (m.replyTo) {
            const who = m.replyTo.senderId === currentUserId ? 'شما' : (m.replyTo.senderName || chats[cur].n);
            const whoEl = (who === 'شما' || !m.replyTo.senderId)
                ? `<b>${esc(who)}</b>`
                : `<b class="fwdname" data-uid="${m.replyTo.senderId}">${esc(who)}</b>`;   // کلیک روی نام → چت با او
            quote = `<div class="quote" data-go-sid="${esc(m.replyTo.sid)}">${whoEl}${esc(m.replyTo.text)}</div>`;
        } else if (r) {
            quote = `<div class="quote" data-go="${r.id}"><b>${r.who === 'out' ? 'شما' : esc(chats[cur].n)}</b>${esc(r.text)}</div>`;
        }
        const isPinned = !!m.sid && pins.some(p => p.sid === m.sid); // [pin]
        /* نام نویسندهٔ پیام در گروه/کانال (کلیک → چت با او) */
        const nameEl = (m.who === 'in' && chats[cur].t !== 'user' && m.senderName)
            ? `<button class="sendername${m.senderId && m.senderId !== currentUserId ? ' fwdname' : ''}"${m.senderId ? ` data-uid="${m.senderId}"` : ''}>${esc(m.senderName)}</button>`
            : '';
        /* برچسب بازارسال: نام فرستندهٔ اصلی (کلیکپذیر) یا «پنهان» */
        const fwd = (m.fwd || m.fwdFrom)
            ? `<div class="fwd">باز ارسال از <b${m.fwdFrom && m.fwdFrom.id ? ` class="fwdname" data-uid="${m.fwdFrom.id}"` : ''}>${esc(m.fwdFrom ? (m.fwdFrom.name || 'نام پنهان') : m.fwd)}</b></div>`
            : '';
        return `<div class="m ${m.who}${sel.has(m.id) ? ' selected' : ''}" data-id="${m.id}">` +
            nameEl +
            fwd +
            quote +
            `<span class="txt">${esc(m.text)}</span>` +
            (m.reacts.length ? `<div class="reacts">${m.reacts.map(e => `<span class="react" data-e="${e}">${e} 1</span>`).join('')}</div>` : '') +
            `<small>${isPinned ? '📌 ' : ''}${m.edited ? 'ویرایش‌شده ' : ''}${m.time}</small></div>`
    }).join('');
    msgsEl.scrollTop = bottom ? 1e7 : prev;
    renderPinBar(); // [pin]
    $('#chat').classList.toggle('selecting', selecting);
    $('#selCount').textContent = sel.size + ' پیام انتخاب شد';
}
function openChat(i) {
    if (i < 0 || !chats[i]) return;
    cur = i; chats[i].b = 0; selecting = false; sel.clear(); clearBar(); closeCtx();
    const c = chats[i]; $('#cName').textContent = c.n; $('#cAv').textContent = c.a; $('#cAv').style.background = c.c;
    renderList(); app.classList.add('in-chat'); headerState();
    if (c.sid && !c.loaded) loadMessages(c); else renderMsgs(true);
    showStatus(); // وضعیت آنلاین/آخرین بازدید
}
/* بارگذاری پیام‌های یک گفتگوی واقعی از سرور */
async function loadMessages(c) {
    msgsEl.innerHTML = '<div class="day">در حال بارگذاری…</div>';
    try {
        const list = await Chat.getMessages(c.sid, null, 30);
        c.msgs = (list || []).map(mapMessage); c.loaded = true;
        if (chats[cur] === c) renderMsgs(true);
    } catch (e) { msgsEl.innerHTML = ''; toast('خطا در بارگذاری پیام‌ها'); }
}

/* ---------- بارگذاری فهرست گفتگوها از سرور (openSid = گفتگویی که باید باز شود) ---------- */
async function loadConversations(openSid) {
    try {
        const list = await Chat.getConversations();
        chats = (list || []).map(mapConversation);
        renderList();
        const i = openSid ? chats.findIndex(c => c.sid === openSid) : -1;
        if (i >= 0) openChat(i);
        else if (chats.length) openChat(0);
        else { msgsEl.innerHTML = ''; $('#cName').textContent = ''; }
    } catch (e) { toast('خطا در دریافت گفتگوها'); }
}

/* ---------- جستجوی کاربر (برای شروع چت دوطرفه) ---------- */
let searchTimer = null;

/* نمایش نتایج جستجو در همان ناحیهٔ فهرست */
function renderSearchResults(list) {
    searchMode = true;
    const box = $('#items');
    box.innerHTML = '';
    if (!list.length) { box.innerHTML = '<div class="day">کاربری با این شماره/نام کاربری پیدا نشد</div>'; return }
    list.forEach(u => {
        const name = u.name || ('کاربر ' + u.id);
        const el = document.createElement('div');
        el.className = 'item'; el.tabIndex = 0; el.dataset.uid = u.id;
        el.innerHTML = `<div class="av" style="background:${colorFor(u.id)}">${esc([...name][0].toUpperCase())}</div><div class="meta"><div class="row"><span class="name">${esc(name)}</span></div><div class="row"><span class="sub">برای شروع گفتگو کلیک کنید</span></div></div>`;
        box.appendChild(el);
    });
}

/* خروج از حالت جستجو و بازگشت به فهرست گفتگوها */
function exitSearch() { if (searchMode) { searchMode = false; renderList() } }

/* اجرای جستجو در سرور (سرور حداقل ۵ کاراکتر می‌پذیرد) */
async function runSearch(term) {
    try {
        const list = await Chat.searchUsers(term);
        if (($('#q').value || '').trim() !== term) return; // نتیجهٔ دیررس را نادیده بگیر
        renderSearchResults(list || []);
    } catch (e) { toast(e.message || 'جستجو ناموفق بود'); }
}

/* ساخت (یا باز کردن) گفتگوی خصوصی با کاربر انتخاب‌شده */
async function startChatWith(userId) {
    try {
        const id = await Chat.startDirectChat(userId);
        await Chat.joinConversation(id).catch(() => { });
        $('#q').value = ''; searchMode = false;
        await loadConversations(id);
    } catch (e) { toast(e.message || 'ایجاد گفتگو ناموفق بود'); }
}

/* [fwd] رفتن به چت با کاربر: اگر گفتگو وجود دارد باز میشود، وگرنه ساخته میشود و اولین پیام قابل ارسال است */
async function openChatWithUser(userId) {
    if (!userId || userId === currentUserId) return;
    const existing = chats.findIndex(c => c.t === 'user' && c.peerId === userId);
    if (existing >= 0) { openChat(existing); return; }
    await startChatWith(userId);   // گفتگو نبود → ساخته میشود و باز میشود
}

/* ---------- اتصال رویدادهای SignalR به رابط کاربری ---------- */
if (window.Chat) {
    // پیام تازه از سرور (هم پیام دیگران و هم بازتاب پیام خودمان)
    Chat.onReceiveMessage(msg => {
        const c = chats.find(x => x.sid === msg.conversationId);
        if (!c) return;
        c.msgs.push(mapMessage(msg));
        c.loaded = true;
        c.lastMsg = msg.content; c.lastTime = timeOf(msg.createdAt);   // بهروزرسانی پیشنمایش لیست
        c.lastMsgSenderId = msg.senderId;
        if (chats[cur] === c) renderMsgs(true); else c.b = (c.b || 0) + 1;
        renderList();
    });
    // گفتگوی خصوصی تازه ساخته شد → به گروهش بپیوند و فهرست را دوباره از سرور بگیر
    Chat.onConversationCreated(id => { Chat.joinConversation(id).catch(() => { }); loadConversations(); });
    // گزارش وضعیت اتصال در کنسول (برای عیب‌یابی)
    Chat.onStatusChange(s => console.log('[Chat] وضعیت اتصال:', s.state));

    // [pin] تغییر سنجاق (برای همه یا فقط برای خودم)
    if (Chat.onPinChanged) {
        Chat.onPinChanged(r => {
            const c = chats.find(x => x.sid === r.conversationId);
            if (!c) return;
            c.pins = (c.pins || []).filter(p => p.sid !== r.messageId);
            if (r.pinned && r.message) {
                c.pins.push({ sid: r.messageId, text: r.message.content, shared: r.shared });
                c.pinIdx = c.pins.length - 1;
            } else {
                c.pinIdx = Math.max(0, Math.min(c.pinIdx || 0, c.pins.length - 1));
            }
            if (chats[cur] === c) renderMsgs();
        });
    }

    // ویرایش پیام (برای هر دو طرف)
    if (Chat.onMessageEdited) {
        Chat.onMessageEdited(d => {
            const c = chats.find(x => x.sid === d.conversationId);
            if (!c) return;

            const m = c.msgs.find(x => x.sid === d.id);
            if (m) { m.text = d.content; m.edited = !!d.editedAt; }

            // آپدیت پیش‌نمایش لیست، اگه آخرین پیام بود
            const last = real(c.msgs).pop();
            if (last && last.sid === d.id) c.lastMsg = d.content;

            // آپدیت نقل‌قول‌ها و سنجاق‌ها
            c.msgs.forEach(x => { if (x.replyTo && x.replyTo.sid === d.id) x.replyTo.text = d.content; });
            (c.pins || []).forEach(p => { if (p.sid === d.id) p.text = d.content; });

            if (chats[cur] === c) renderMsgs();
            renderList();
        });
    }

    // تغییر لحظه‌ای وضعیت آنلاین از سرور
    Chat.onUserStatusChanged(({ userId, online, lastSeen }) => {
        chats.filter(c => c.t === 'user' && c.peerId === userId)
            .forEach(c => { c.online = online; c.lastSeen = lastSeen; });
        renderList();
        showStatus();
    });
    Chat.onMessageDeleted(r => applyDeleted(r.conversationId, r.messageIds));
    loadConversations();
} else {
    renderList();
    toast('ارتباط با سرور چت برقرار نشد');
}

/* ---------- حذف پیام از رابط کاربری (رویداد MessageDeleted سرور) ---------- */
/* conversationId + messageIds (شناسههای سروری) پیامهای حذفشده را از همهٔ گفتگوها پاک میکند */
function applyDeleted(conversationId, messageIds) {
    const ids = new Set((messageIds || []).map(String));
    const c = chats.find(x => x.sid === conversationId);
    if (!c) return;
    c.msgs = c.msgs.filter(m => !m.sid || !ids.has(m.sid));
    /* اگر آخرین پیامِ لیست حذف شده، پیشنمایش لیست هم خالی میشود */
    if (c.lastMsg && c.msgs.length === 0) { c.lastMsg = ''; c.lastTime = '' }
    if (chats[cur] === c) renderMsgs();
    renderList();
}

$('#items').addEventListener('click', e => {
    const it = e.target.closest('.item'); if (!it) return;
    if (it.dataset.uid) startChatWith(+it.dataset.uid);   // نتیجهٔ جستجوی کاربر → ساخت گفتگوی خصوصی
    else openChat(+it.dataset.i);                          // آیتم گفتگوی موجود
});
$('#chatBack').onclick = () => app.classList.remove('in-chat');
/* جستجو: با ۵ کاراکتر یا بیشتر، جستجوی کاربر در سرور انجام می‌شود؛ در غیر این صورت فهرست گفتگوها فیلتر می‌شود */
$('#q').oninput = () => {
    const term = $('#q').value.trim();
    clearTimeout(searchTimer);
    if (term.length < 5) { if (searchMode) exitSearch(); else renderList(); return }
    searchTimer = setTimeout(() => runSearch(term), 300);
};
/* فوکوس روی جستجوی کاربر (دکمهٔ «پیام جدید» و آیتم «مخاطبین») */
function focusSearch() {
    app.classList.remove('in-chat');
    const q = $('#q'); q.focus(); q.select();
    toast('شماره موبایل یا نام کاربری کاربر را کامل وارد کنید');
}
$('#list .fab').onclick = focusSearch;

/* ---------- context menu ---------- */
function openCtx(id, x, y) {
    const m = find(id); if (!m) return; ctxId = id;
    mm.classList.remove('open'); sm.classList.remove('open');
    const isPinned = !!m.sid && (chats[cur].pins || []).some(p => p.sid === m.sid); // [pin]
    const it = [['reply', 'i-reply', 'پاسخ'], m.who === 'out' && ['edit', 'i-pen', 'ویرایش'], ['copy', 'i-copy', 'کپی متن'], ['pin', 'i-pin', isPinned ? 'برداشتن سنجاق' : 'سنجاق کردن'], ['fwd', 'i-fwd', 'باز ارسال'], ['select', 'i-check', 'انتخاب'], ['del', 'i-trash', 'حذف', 'danger']].filter(Boolean);
    ctx.innerHTML = `<div class="rbar">${EMO.map(e => `<button data-e="${e}" class="${m.reacts.includes(e) ? 'mine' : ''}">${e}</button>`).join('')}</div>` +
        `<div class="cmenu">${it.map(([a, ic, t, c]) => `<button data-a="${a}" class="${c || ''}"><svg><use href="#${ic}"/></svg>${t}</button>`).join('')}</div>`;
    ctx.classList.add('open');
    const w = ctx.offsetWidth, h = ctx.offsetHeight;
    ctx.style.left = Math.max(8, Math.min(x - w / 2, innerWidth - w - 8)) + 'px';
    ctx.style.top = Math.max(8, Math.min(y, innerHeight - h - 8)) + 'px';
}
function closeCtx() { ctx.classList.remove('open'); ctxId = null }
ctx.addEventListener('click', e => {
    e.stopPropagation();
    const id = ctxId, m = find(id); if (!m) return;
    const r = e.target.closest('.rbar button');
    if (r) { toggleReact(m, r.dataset.e); closeCtx(); return }
    const b = e.target.closest('[data-a]'); if (!b) return;
    closeCtx();
    ({
        reply() { replyTo = id; editing = null; showBar('پاسخ به ' + (m.who === 'out' ? 'شما' : (m.senderName || chats[cur].n)), m.text); txt.focus() }, // [reply]
        edit() { editing = id; replyTo = null; showBar('ویرایش پیام', m.text); txt.value = m.text; syncSend(); txt.focus() },
        copy() { copyText(m.text) },
        pin() { // [pin]
            const c = chats[cur];
            if (!m.sid) return toast('این پیام هنوز ارسال نشده است');
            const fail = err => toast(err.message || 'سنجاق نشد');
            if ((c.pins || []).some(p => p.sid === m.sid)) {
                Chat.pinMessage(c.sid, m.sid, false, false).catch(fail);
                return;
            }
            openOpt('سنجاق کردن پیام', [
                { t: 'فقط برای من', fn() { Chat.pinMessage(c.sid, m.sid, true, false).catch(fail) } },
                { t: c.t === 'user' ? 'برای من و ' + c.n : 'برای همه', fn() { Chat.pinMessage(c.sid, m.sid, true, true).catch(fail) } }
            ]);
        },
        fwd() { openFwd([id]) },
        select() { selecting = true; sel = new Set([id]); renderMsgs() },
        del() { openDel([id]) }
    })[b.dataset.a]();
});
function toggleReact(m, e) { const i = m.reacts.indexOf(e); i < 0 ? m.reacts.push(e) : m.reacts.splice(i, 1); renderMsgs() }
/* کپی: ابتدا به‌صورت همزمان با execCommand (در کلیک کاربر)، سپس clipboard API به‌عنوان تکمیل */
function copyText(t) {
    try {
        const a = document.createElement('textarea');
        a.value = t; a.setAttribute('readonly', '');
        a.style.cssText = 'position:fixed;top:0;left:0;opacity:0;pointer-events:none';
        document.body.appendChild(a);
        a.focus(); a.select(); a.setSelectionRange(0, t.length);
        document.execCommand('copy');
        a.remove();
    } catch (_) { }
    try { navigator.clipboard && navigator.clipboard.writeText && navigator.clipboard.writeText(t).catch(() => { }) } catch (_) { }
    toast('متن کپی شد');
}
msgsEl.addEventListener('click', e => {
    e.stopPropagation();
    /* [fwd] کلیک روی نام فرستندهٔ اصلیِ پیام بازارسالشده → چت با او (اگر گفتگو نبود ساخته میشود) */
    const fn = e.target.closest('.fwdname');
    if (fn && fn.dataset.uid) { openChatWithUser(+fn.dataset.uid); return; }
    /* [reply] کلیک روی نقلقول → اسکرول به پیام اصلی */
    const q = e.target.closest('.quote');
    if (q) {
        const t = q.dataset.goSid ? msgs().find(x => x.sid === q.dataset.goSid) : find(+q.dataset.go);
        t ? goTo(t.id) : toast('پیام اصلی در پیام‌های بارگذاری‌شده نیست');
        return;
    }
    const el = e.target.closest('.m'); if (!el) { closeCtx(); return }
    const id = +el.dataset.id, m = find(id);
    const r = e.target.closest('.react'); if (r) { toggleReact(m, r.dataset.e); return }
    if (selecting) { sel.has(id) ? sel.delete(id) : sel.add(id); renderMsgs(); return }
    openCtx(id, e.clientX, e.clientY);
});
msgsEl.addEventListener('contextmenu', e => { const el = e.target.closest('.m'); if (!el) return; e.preventDefault(); e.stopPropagation(); if (!selecting) openCtx(+el.dataset.id, e.clientX, e.clientY) });
msgsEl.addEventListener('scroll', closeCtx);
function goTo(id) { const el = msgsEl.querySelector(`[data-id="${id}"]`); if (!el) return; el.scrollIntoView({ block: 'center', behavior: 'smooth' }); el.classList.add('flash'); setTimeout(() => el.classList.remove('flash'), 1000) }
/* [pin] کلیک روی نوار سنجاق: پرش به پیام و سپس رفتن به سنجاق بعدی */
$('#pinbar').onclick = () => {
    const c = chats[cur]; if (!c || !c.pins || !c.pins.length) return;
    const p = c.pins[c.pinIdx];
    const t = msgs().find(x => x.sid === p.sid);
    t ? goTo(t.id) : toast('پیام سنجاق‌شده در پیام‌های بارگذاری‌شده نیست');
    c.pinIdx = (c.pinIdx - 1 + c.pins.length) % c.pins.length;
    renderPinBar();
};

/* ---------- reply / edit bar ---------- */
function showBar(t, s) { $('#cbT').textContent = t; $('#cbS').textContent = s; $('#ctxbar').classList.add('on') }
function clearBar() { replyTo = editing = null; $('#ctxbar').classList.remove('on'); txt.value = ''; syncSend() }
$('#cbX').onclick = clearBar;

/* ---------- selection ---------- */
$('#selClose').onclick = () => { selecting = false; sel.clear(); renderMsgs() };
$('#selFwd').onclick = () => sel.size && openFwd([...sel]);
$('#selDel').onclick = () => sel.size && openDel([...sel]);

/* ---------- delete ---------- */
function openDel(ids) {
    pending = ids; const c = chats[cur];
    $('#delT').textContent = ids.length > 1 ? `حذف ${ids.length} پیام` : 'حذف پیام';
    $('#delQ').textContent = ids.length > 1 ? 'آیا اطمینان دارید که می‌خواهید این پیام‌ها را حذف کنید؟' : 'آیا اطمینان دارید که می‌خواهید این پیام را حذف کنید؟';
    $('#delOpt').style.display = c.saved ? 'none' : 'flex';
    $('#delAllT').textContent = 'حذف برای ' + c.n; $('#delAll').checked = false;
    $('#delModal').classList.add('open');
}
$('#delNo').onclick = () => $('#delModal').classList.remove('open');
$('#delYes').onclick = () => {
    const forAll = $('#delAll').checked;   // تیک «حذف برای همه»
    const ids = pending;                   // شناسههای محلی پیامها (تکی یا چندتایی)
    const c = chats[cur];
    $('#delModal').classList.remove('open');

    if (c.sid && window.Chat) {
        // گفتگوی واقعی → حذف در سرور (SignalR)؛ UI با رویداد MessageDeleted بهروز میشود
        const serverIds = ids.map(id => find(id)).filter(Boolean).map(m => m.sid).filter(Boolean);
        if (serverIds.length) {
            Chat.deleteMessages(c.sid, serverIds, forAll).catch(err => toast(err.message || 'حذف نشد'));
        }
    } else {
        // گفتگوی محلی (دمو)
        chats[cur].msgs = msgs().filter(m => !ids.includes(m.id));
        if (ids.includes(editing) || ids.includes(replyTo)) clearBar();
        pending = [];
        renderMsgs(); renderList(); toast('حذف شد');
    }
    selecting = false; sel.clear(); pending = [];
};

/* ---------- forward ---------- */
let shareMode = false, fwdHide = false;
function openFwd(ids) {
    pending = ids; shareMode = false; fwdHide = false;
    $('#fwdT').textContent = 'باز ارسال به...';
    $('#fwdList').innerHTML = chats.map((c, i) => `<div class="item" data-i="${i}"><div class="av" style="background:${c.c};width:44px;height:44px">${esc(c.a)}</div><div class="meta"><span class="name">${esc(c.n)}</span></div></div>`).join('') +
        `<label class="chk fwdhide"><input type="checkbox" id="fwdHideName"><span>پنهان کردن نام فرستندهٔ اصلی</span></label>`;
    $('#fwdModal').classList.add('open');
}
$('#fwdNo').onclick = () => $('#fwdModal').classList.remove('open');
$('#fwdList').addEventListener('change', e => { if (e.target.id === 'fwdHideName') fwdHide = e.target.checked });
$('#fwdList').onclick = async e => {
    const it = e.target.closest('.item'); if (!it || e.target.id === 'fwdHideName') return;
    const to = +it.dataset.i, from = chats[cur];
    const cTo = chats[to];
    const wasShare = shareMode; shareMode = false;
    $('#fwdModal').classList.remove('open');

    if (wasShare) {
        selecting = false; sel.clear(); pending = [];
        openChat(to); toast('مخاطب ارسال شد');
        return;
    }

    const ids = pending; pending = []; selecting = false; sel.clear();
    const isReal = cTo.sid && from.sid && window.Chat && ids.length && ids.every(id => { const m = find(id); return m && m.sid });
    if (isReal) {
        // بازارسال واقعی در سرور (SignalR)؛ پیام با رویداد ReceiveMessage در گفتگوی مقصد ظاهر میشود
        const serverIds = ids.map(id => find(id).sid);
        try {
            await Chat.forwardMessages(serverIds, [cTo.sid], [], fwdHide);
            openChat(to); toast('پیام باز ارسال شد');
        } catch (err) { toast(err.message || 'باز ارسال نشد'); }
    } else {
        // گفتگوی محلی (دمو)
        ids.map(find).filter(Boolean).forEach(m => cTo.msgs.push(M('out', m.text, nowT(), { fwd: m.fwdFrom ? m.fwdFrom.name : (m.fwd || from.n) })));
        openChat(to); toast('پیام باز ارسال شد');
    }
};
document.querySelectorAll('.modal-back').forEach(b => b.addEventListener('click', e => { if (e.target === b) b.classList.remove('open') }));

/* ---------- send ---------- */
function syncSend() { $('#sendIc').setAttribute('href', txt.value.trim() || editing ? '#i-send' : '#i-mic') }
function send() {
    const v = txt.value.trim(); if (!v) return;
    const c = chats[cur]; if (!c) return;
    if (editing) {
        const m = find(editing);
        const sid = m && m.sid;
        const changed = m && m.text !== v;
        clearBar();
        if (changed) {
            if (c.sid && sid) {
                // گفتگوی واقعی → سرور؛ UI با رویداد MessageEdited آپدیت می‌شه
                Chat.editMessage(sid, v).catch(err => toast(err.message || 'ویرایش نشد'));
            } else {
                // گفتگوی محلی (دمو)
                m.text = v; m.edited = true; renderMsgs(false); renderList();
            }
        }
        return;
    }
    /* ارسال پیام جدید (با ریپلای در صورت باز بودن نوار پاسخ) */
    const m0 = find(replyTo);                                       // پیام مرجعِ ریپلای (از منوی پیام)
    const replyId = m0 && m0.sid ? m0.sid : (ChatReply ? ChatReply.id : null);  // شناسهٔ سروری (قبل از clearBar خوانده میشود)
    const replyLocal = replyTo || (ChatReply ? ChatReply.localId : null);       // شناسهٔ محلی (دمو)
    clearBar();
    if (c.sid && window.Chat) {
        // گفتگوی واقعی → سرور (SignalR)
        Chat.sendMessage(c.sid, v, replyId).catch(err => toast(err.message || 'ارسال نشد'));
    } else {
        // گفتگوی محلی (دمو)
        c.msgs.push(M('out', v, nowT(), { reply: replyLocal }));
        renderMsgs(true); renderList();
    }
}
$('#send').onclick = send;
txt.addEventListener('input', syncSend);
txt.addEventListener('keydown', e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send() } });

/* ---------- sidebar menus & settings ---------- */
$('#menuBtn').onclick = e => { e.stopPropagation(); sm.classList.remove('open'); closeCtx(); mm.classList.toggle('open') };
$('#sMore').onclick = e => { e.stopPropagation(); mm.classList.remove('open'); closeCtx(); sm.classList.toggle('open') };
document.addEventListener('click', () => { mm.classList.remove('open'); sm.classList.remove('open'); $('#chatMenu').classList.remove('open'); closeCtx() });
document.addEventListener('keydown', e => { if (e.key === 'Escape') { closeCtx(); document.querySelectorAll('.modal-back').forEach(b => b.classList.remove('open')); if (selecting) { selecting = false; sel.clear(); renderMsgs() } } });
mm.addEventListener('click', e => {
    const b = e.target.closest('button'); if (!b) return;
    const a = b.dataset.act;
    if (a === 'newgroup') openNew('group');
    if (a === 'newchannel') openNew('channel');
    if (a === 'settings') { app.classList.add('show-settings'); mm.classList.remove('open') }
    if (a === 'saved') { openChat(chats.findIndex(c => c.saved)); mm.classList.remove('open') }
    if (a === 'contacts') { e.stopPropagation(); mm.classList.remove('open'); focusSearch() }
    if (a === 'night') { e.stopPropagation(); const d = document.documentElement; const on = d.dataset.theme !== 'dark'; d.dataset.theme = on ? 'dark' : 'light'; $('#swNight').classList.toggle('on', on) }
    if (a === 'anim') { e.stopPropagation(); const on = !$('#swAnim').classList.contains('on'); $('#swAnim').classList.toggle('on', on); document.body.classList.toggle('noanim', !on) }
});
/* ---------- new group / channel (two steps) ---------- */
let newKind = null, newData = { name: '', desc: '' };
/* نمایش مرحله ۱ یا ۲ (مستقل از CSS) */
function showStep(n) {
    const a = $('#newStep1'), b = $('#newStep2');
    a.hidden = n !== 1; b.hidden = n !== 2;
    a.style.display = n === 1 ? 'block' : 'none';
    b.style.display = n === 2 ? 'block' : 'none';
}
function openNew(kind) {
    newKind = kind; const ch = kind === 'channel';
    newData = { name: '', desc: '' };
    $('#nLabel').textContent = ch ? 'نام کانال' : 'نام گروه';
    $('#nDesc').classList.toggle('on', ch);
    $('#nName').value = ''; $('#nDescIn').value = ''; $('#nField').classList.remove('bad');
    $('#nCam').innerHTML = '<svg><use href="#i-camera"/></svg>';
    showStep(1);
    // متن‌های مرحله ۲ را بر اساس نوع تنظیم می‌کند
    $('#nPubT').textContent = ch ? 'کانال عمومی' : 'گروه عمومی';
    $('#nPrvT').textContent = ch ? 'کانال خصوصی' : 'گروه خصوصی';
    mm.classList.remove('open');
    $('#newModal').classList.add('open');
    setTimeout(() => $('#nName').focus(), 50);
}
function closeNew() { $('#newModal').classList.remove('open'); newKind = null }
$('#nNo').onclick = closeNew;
$('#nName').addEventListener('input', () => {
    const v = $('#nName').value.trim(); $('#nField').classList.remove('bad');
    $('#nCam').innerHTML = v ? esc([...v][0].toUpperCase()) : '<svg><use href="#i-camera"/></svg>';
});
/* مرحله ۱ → ۲: نام را ذخیره و صفحه خصوصی/عمومی را نشان می‌دهد */
$('#nYes').onclick = () => {
    const v = $('#nName').value.trim();
    if (!v) { $('#nField').classList.add('bad'); $('#nName').focus(); return }
    newData.name = v; newData.desc = $('#nDescIn').value.trim();
    showStep(2);
    resetPrivStep();
};
$('#nName').addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); $('#nYes').click() } });
$('#nDescIn').addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); $('#nYes').click() } });
/* ---------- step 2: privacy + link ---------- */
const nLinkInput = $('#nLink'), nLinkHint = $('#nLinkHint'), nLinkPrefix = $('#nLinkPrefix');
function resetPrivStep() {
    document.querySelector('input[name="npriv"][value="public"]').checked = true;
    nLinkInput.value = ''; nLinkInput.readOnly = false; nLinkPrefix.textContent = 't.me/';
    nLinkHint.textContent = ''; nLinkHint.className = 'nlinkhint';
    setTimeout(() => nLinkInput.focus(), 50);
}
/* بررسی در دسترس بودن لینک در میان چت‌های موجود */
function linkTaken(u) { return chats.some(c => c.link && c.link.toLowerCase() === u.toLowerCase()) }
document.querySelectorAll('input[name="npriv"]').forEach(r => r.addEventListener('change', e => {
    const priv = e.target.value;
    if (priv === 'private') {
        // لینک دعوت تصادفی تولید می‌شود
        const code = Math.random().toString(36).slice(2, 10);
        nLinkPrefix.textContent = 't.me/+';
        nLinkInput.value = code; nLinkInput.readOnly = true;
        nLinkHint.textContent = 'این لینک دعوت شماست. می‌توانید آن را کپی کنید.';
        nLinkHint.className = 'nlinkhint';
    } else {
        nLinkPrefix.textContent = 't.me/';
        nLinkInput.value = ''; nLinkInput.readOnly = false;
        nLinkInput.focus(); checkLink();
    }
}));
nLinkInput.addEventListener('input', () => { if (!nLinkInput.readOnly) checkLink() });
nLinkInput.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); $('#nSave').click() } });
function checkLink() {
    const v = normUser(nLinkInput.value).toLowerCase();
    if (nLinkInput.value !== v) nLinkInput.value = v;
    if (!v) { nLinkHint.textContent = ''; nLinkHint.className = 'nlinkhint'; return }
    if (v.length < 5) { nLinkHint.textContent = 'حداقل ۵ کاراکتر لازم است.'; nLinkHint.className = 'nlinkhint bad'; return }
    if (linkTaken(v)) { nLinkHint.textContent = 'این لینک قبلاً استفاده شده است.'; nLinkHint.className = 'nlinkhint bad'; return }
    nLinkHint.textContent = 'لینک در دسترس است.'; nLinkHint.className = 'nlinkhint ok';
}
/* رد کردن مرحله ۲ بدون لینک */
$('#nSkip').onclick = () => finishNew(null);
/* ذخیره با لینک انتخابی */
$('#nSave').onclick = () => {
    const priv = document.querySelector('input[name="npriv"]:checked').value;
    if (priv === 'public') {
        const v = normUser(nLinkInput.value).toLowerCase();
        if (v.length < 5 || linkTaken(v)) { nLinkHint.textContent = v.length < 5 ? 'حداقل ۵ کاراکتر لازم است.' : 'این لینک قبلاً استفاده شده است.'; nLinkHint.className = 'nlinkhint bad'; nLinkInput.focus(); return }
        finishNew(v);
    } else {
        finishNew('+' + nLinkInput.value);
    }
};
function finishNew(link) {
    const ch = newKind === 'channel';
    const colors = ['#7b8fa1', '#3dc6b0', '#4caf73', '#f6a43c', '#4aa8f0', '#f0615c', '#a07be0'];
    const priv = document.querySelector('input[name="npriv"]:checked').value;
    const nc = {
        t: ch ? 'channel' : 'group', n: newData.name, desc: newData.desc,
        c: colors[Math.floor(Math.random() * colors.length)], a: [...newData.name][0].toUpperCase(),
        priv, link: link || '',
        msgs: [M('in', ch ? 'کانال ساخته شد' : 'گروه ساخته شد', nowT())]
    };
    // TODO: ساخت واقعی گروه/کانال در سرور (API)
    chats.unshift(nc); renderList();
    closeNew(); openChat(0); toast(ch ? 'کانال ساخته شد' : 'گروه ساخته شد');
}
/* ---------- copy phone / username ---------- */
document.querySelectorAll('.info.copy').forEach(el => {
    const go = () => { copyText(el.dataset.copy); toast(el.dataset.msg) };
    el.onclick = go; el.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go() } };
});

/* ---------- sub pages ---------- */
document.querySelectorAll('[data-go]').forEach(b => b.onclick = () => { if (b.dataset.go === 'secp') renderSec(); app.classList.add('show-' + b.dataset.go) });
document.querySelectorAll('[data-back]').forEach(b => b.onclick = () => app.classList.remove('show-' + b.dataset.back));

/* ---------- edit profile ---------- */
function syncProfile() {
    const f = $('#pfFirst').value.trim(), l = $('#pfLast').value.trim();
    document.querySelector('.cover b').textContent = (f + ' ' + l).trim() || '—';
}
$('#pfFirst').oninput = $('#pfLast').oninput = syncProfile;
/* username: only a-z 0-9 _ ; Persian-keyboard letters are mapped to the Latin key at the same position */
const FA = { 'ض': 'q', 'ص': 'w', 'ث': 'e', 'ق': 'r', 'ف': 't', 'غ': 'y', 'ع': 'u', 'ه': 'i', 'خ': 'o', 'ح': 'p', 'ش': 'a', 'س': 's', 'ی': 'd', 'ي': 'd', 'ب': 'f', 'ل': 'g', 'ا': 'h', 'ت': 'j', 'ن': 'k', 'م': 'l', 'ظ': 'z', 'ط': 'x', 'ز': 'c', 'ر': 'v', 'ذ': 'b', 'د': 'n', 'پ': 'm' };
const normUser = s => s.replace(/[۰-۹]/g, d => d.charCodeAt(0) - 1776).replace(/[٠-٩]/g, d => d.charCodeAt(0) - 1632)
    .replace(/./gu, c => FA[c] || c).replace(/[^A-Za-z0-9_]/g, '');
const siteBase = () => /^https?:/.test(location.protocol) ? location.origin : 'https://example.com';
function syncUser() {
    const v = $('#pfUser').value;
    $('#infoUser').textContent = v || '—'; $('#infoUserRow').dataset.copy = v;
    $('#pfLink').textContent = siteBase() + '/' + v;
}
$('#pfUser').oninput = e => { const v = normUser(e.target.value); if (v !== e.target.value) e.target.value = v; syncUser() };
syncUser();

/* save button: appears only when something changed, submits the form to its action */
const pf = $('#pfForm');
const snap = () => JSON.stringify([...new FormData(pf)].map(([k, v]) => [k, v instanceof File ? v.name + v.size : v]));
let pfBase = snap();
const pfCheck = () => { $('#pfSave').hidden = snap() === pfBase };
pf.addEventListener('input', pfCheck); pf.addEventListener('change', pfCheck);
pf.addEventListener('submit', async e => {
    e.preventDefault();
    if ($('#pfSave').hidden) return;
    $('#pfSave').disabled = true;
    try {
        const r = await fetch(pf.action, { method: pf.method || 'POST', body: new FormData(pf), credentials: 'same-origin' });
        if (!r.ok) throw 0;
        pfBase = snap(); pfCheck(); toast('تغییرات ذخیره شد');
    } catch (_) { toast('ذخیره نشد، دوباره تلاش کنید') }
    $('#pfSave').disabled = false;
});
$('#bigAv').onclick = () => $('#avFile').click();
$('#bigAv').onkeydown = e => { if (e.key === 'Enter') $('#avFile').click() };
$('#avFile').onchange = e => {
    const f = e.target.files[0]; if (!f) return;
    const r = new FileReader(); r.onload = () => {
        $('#bigAv').style.backgroundImage = `url(${r.result})`; $('#bigAv').innerHTML = '';
        window.profilePhoto = r.result; toast('عکس پروفایل تغییر کرد')
    };
    r.readAsDataURL(f);
};
$('#viewPh').onclick = () => {
    if (window.profilePhoto) { const w = open(); w && (w.document.write('<img src="' + window.profilePhoto + '" style="max-width:100%">')) }
    else toast('عکسی تنظیم نشده است');
};
$('#bdBtn').onclick = () => { const d = $('#bdIn'); d.hidden = false; d.style.cssText = 'position:absolute;opacity:0;pointer-events:none'; d.showPicker ? d.showPicker() : d.click() };
$('#bdIn').onchange = e => {
    const v = e.target.value; if (!v) { $('#bdTxt').textContent = 'افزودن'; return }
    $('#bdTxt').textContent = new Date(v).toLocaleDateString('fa-IR', { year: 'numeric', month: 'long', day: 'numeric' });
};

/* ---------- data & storage ---------- */
(function () {
    const kinds = ['مخاطبین', 'چت های خصوصی', 'گروه ها', 'کانالها'];
    const secs = ['دانلود خودکار عکس ها', 'دانلود خودکار ویدئوها و گیف ها', 'دانلود خودکار فایل ها'];
    const fa = n => n.toLocaleString('fa-IR');
    $('#dataBody').innerHTML = secs.map((s, i) =>
        `<div class="sh">${s}</div>` + kinds.map(k => `<label class="chk"><input type="checkbox" checked>${k}</label>`).join('') +
        (i < 2 ? '<div class="sep" style="margin-top:8px"></div>' : '')).join('') +
        `<div class="rng"><div class="top"><b style="font-weight:500">حداکثر اندازه فایل</b><span id="rngV">تا ${fa(5)} مگابایت</span></div>
     <input type="range" id="rng" min="1" max="20" value="5"></div>`;
    $('#rng').oninput = e => $('#rngV').textContent = 'تا ' + fa(+e.target.value) + ' مگابایت';
})();
/* ---------- chat header menu (⋮) ---------- */
const cm = $('#chatMenu');
const ctype = c => c.saved ? 'saved' : (c.t || 'user');
function headerState() {
    const c = chats[cur]; if (!c) return;
    $('#cBell').hidden = ctype(c) !== 'channel';
    $('#cBellIc').setAttribute('href', c.muted ? '#i-bellx' : '#i-bell');
}
function chatMenuItems(c) {
    const t = ctype(c);
    const mute = ['i-bellx', c.muted ? 'صدا دار' : 'بی صدا', 'mute'];
    const selI = ['i-check', 'پیام ها را انتخاب کنید', 'select'];
    const rep = ['i-info', 'گزارش', 'report'];
    if (t === 'channel') return [mute, selI, rep, ['i-trash', 'ترک کانال', 'leave', 1]];
    if (t === 'group') return [mute, selI, rep, ['i-trash', 'ترک گروه', 'leave', 1]];
    if (t === 'saved') return [selI, ['i-clock', 'پاک کردن تاریخچه', 'clear', 1]];
    return [mute, selI, ['i-lock', c.blocked ? 'رفع مسدودی کاربر' : 'مسدود کردن کاربر', 'block'], ['i-contact', 'اشتراک گذاری مخاطب', 'share'], rep,
        ['i-trash', 'حذف مکالمه', 'delchat', 1], ['i-clock', 'پاک کردن تاریخچه', 'clear', 1]];
}
function toggleMute() { const c = chats[cur]; c.muted = !c.muted; headerState(); renderList(); toast(c.muted ? 'بی‌صدا شد' : 'اعلان‌ها فعال شد') }
function removeCurrent() {
    chats.splice(cur, 1); cur = 0; selecting = false; sel.clear(); closeCtx();
    if (chats.length) { openChat(0) } else { msgsEl.innerHTML = ''; $('#cName').textContent = ''; renderList() }
    app.classList.remove('in-chat');
}
const chatActs = {
    mute: toggleMute,
    select() { selecting = true; sel = new Set(); renderMsgs() },
    report() { if (confirm('این گفتگو گزارش شود؟')) {/* TODO: ارسال گزارش به سرور */toast('گزارش ثبت شد') } },
    leave() { const c = chats[cur]; if (confirm((ctype(c) === 'channel' ? 'از کانال' : 'از گروه') + ' «' + c.n + '» خارج می‌شوید؟')) {/* TODO: ترک در سرور */removeCurrent(); toast('خارج شدید') } },
    delchat() { if (confirm('مکالمه با «' + chats[cur].n + '» حذف شود؟')) {/* TODO: حذف در سرور */removeCurrent(); toast('مکالمه حذف شد') } },
    clear() { if (confirm('تاریخچه‌ی پیام‌ها پاک شود؟')) { chats[cur].msgs = []; renderMsgs(); renderList(); toast('تاریخچه پاک شد') } },
    block() { const c = chats[cur]; c.blocked = !c.blocked;/* TODO: مسدودسازی در سرور */toast(c.blocked ? 'کاربر مسدود شد' : 'مسدودی برداشته شد') },
    share() { openFwd([]); shareMode = true; $('#fwdT').textContent = 'اشتراک گذاری مخاطب با…' }
};
$('#cMore').onclick = e => {
    e.stopPropagation(); mm.classList.remove('open'); sm.classList.remove('open'); closeCtx();
    if (cm.classList.contains('open')) { cm.classList.remove('open'); return }
    const c = chats[cur]; if (!c) return;
    cm.innerHTML = chatMenuItems(c).map(([ic, t, a, d]) => `<button data-a="${a}" class="${d ? 'danger' : ''}"><svg><use href="#${ic}"/></svg>${t}</button>`).join('');
    cm.classList.add('open');
};
cm.addEventListener('click', e => { const b = e.target.closest('button'); if (!b) return; cm.classList.remove('open'); chatActs[b.dataset.a]() });
$('#cBell').onclick = toggleMute;

/* ---------- security & privacy ---------- */
const priv = { phone: 'هیچ کس', seen: 'هیچ کس', photo: 'هیچ کس', bday: 'مخاطبین', fwd: 'هیچ کس', join: 'همه' };
const privRows = [['phone', 'مشاهده شماره موبایل من'], ['seen', 'نمایش آخرین بازدید و آنلاین بودن'], ['photo', 'نمایش عکس پروفایل من'], ['bday', 'تاریخ تولد'], ['fwd', 'پیام های هدایت شده'], ['join', 'پیوستن به گروه ها و کانال ها']];
const secState = { twofa: true, lock: false };
const faN = n => n.toLocaleString('fa-IR');
let optItems = [];
function renderSec() {
    const top = (s, ic, t, sub) => `<button class="sopt" data-s="${s}"><svg><use href="#${ic}"/></svg><div><b>${t}</b><small>${sub}</small></div></button>`;
    $('#secBody').innerHTML =
        top('blocked', 'i-userx', 'کاربران مسدود شده', 'کاربر ' + faN(chats.filter(c => c.blocked).length)) +
        top('twofa', 'i-lock', 'تایید دو مرحله ای', secState.twofa ? 'روشن' : 'خاموش') +
        top('lock', 'i-key', 'قفل صفحه نمایش', secState.lock ? 'روشن' : 'خاموش') +
        top('sessions', 'i-device', 'نشست های فعال', faN(2) + ' دستگاه') +
        '<div class="sep" style="margin-top:8px"></div><div class="sh">حریم خصوصی</div>' +
        privRows.map(([k, t]) => `<button class="srow" data-k="${k}"><b>${t}</b><small>${priv[k]}</small></button>`).join('') +
        '<div class="sep" style="margin-top:8px"></div><div class="sh">شماره تلفن</div><button class="srow" data-s="phone"><b>تغییر شماره تلفن</b></button>' +
        '<div class="sep" style="margin-top:8px"></div><div class="sh">حذف حساب کاربری</div><button class="srow" data-s="delacc" style="margin-bottom:16px"><b>حذف حساب کاربری من</b></button>';
}
function openOpt(title, items) {
    $('#optT').textContent = title; optItems = items;
    $('#optList').innerHTML = items.map((it, i) => `<button class="orow" data-i="${i}">${it.sel !== undefined ? `<i class="rad${it.sel ? ' on' : ''}"></i>` : ''}<span><b style="font-weight:500">${esc(it.t)}</b>${it.sub ? `<small>${esc(it.sub)}</small>` : ''}</span></button>`).join('') || '<div class="oempty">موردی نیست</div>';
    $('#optModal').classList.add('open');
}
$('#optList').onclick = e => { const b = e.target.closest('.orow'); if (!b) return; const it = optItems[+b.dataset.i]; $('#optModal').classList.remove('open'); it.fn && it.fn() };
$('#optNo').onclick = () => $('#optModal').classList.remove('open');
$('#secBody').onclick = e => {
    const b = e.target.closest('button'); if (!b) return;
    const k = b.dataset.k, s = b.dataset.s;
    if (k) {
        const title = privRows.find(r => r[0] === k)[1];
        openOpt(title, ['همه', 'مخاطبین', 'هیچ کس'].map(v => ({ t: v, sel: priv[k] === v, fn() { priv[k] = v;/* TODO: ذخیره در سرور */renderSec() } })));
        return;
    }
    if (s === 'blocked') {
        const bl = chats.filter(c => c.blocked);
        if (!bl.length) { toast('کاربر مسدودی ندارید'); return }
        openOpt('کاربران مسدود شده', bl.map(c => ({ t: c.n, sub: 'برای رفع مسدودی بزنید', fn() { c.blocked = false; renderSec(); toast('مسدودی برداشته شد') } })));
    }
    if (s === 'twofa' || s === 'lock') { secState[s] = !secState[s];/* TODO: ذخیره در سرور */renderSec(); toast(secState[s] ? 'روشن شد' : 'خاموش شد') }
    if (s === 'sessions') openOpt('نشست های فعال', [{ t: 'Chrome — Windows', sub: 'این دستگاه' }, { t: 'Telegram — Android', sub: 'فعال' }]);
    if (s === 'phone') {
        const v = prompt('شماره تلفن جدید را وارد کنید (مثال: +98 912 345 6789)'); if (!v) return;
        const n = v.replace(/[۰-۹]/g, d => d.charCodeAt(0) - 1776).trim();
        if (/^\+?[\d\s]{8,16}$/.test(n)) {/* TODO: تغییر شماره در سرور */$('#infoPhone').textContent = n; $('#infoPhone').closest('.info').dataset.copy = n; toast('شماره تغییر کرد') }
        else toast('شماره نامعتبر است');
    }
    if (s === 'delacc' && confirm('حساب شما برای همیشه حذف می‌شود. ادامه می‌دهید؟')) {/* TODO: حذف حساب در سرور */toast('درخواست حذف حساب ثبت شد') }
};
renderSec();
$('#sBack').onclick = () => app.classList.remove('show-settings');
$('#logout').onclick = () => { if (confirm('از حساب خارج می‌شوید؟')) location.href = '/Account/Logout' };

/* ================= وضعیت آنلاین و آخرین بازدید ================= */
document.head.insertAdjacentHTML('beforeend', `<style>
.item .av{position:relative}
.item.online .av::after{content:"";position:absolute;bottom:2px;inset-inline-end:2px;width:12px;height:12px;border-radius:50%;background:#22c55e;border:2px solid #fff}
#cStatus{display:block;font-size:12px}
</style>`);

// نمایش «آنلاین» یا «آخرین بازدید» زیر اسم بالای چت
function showStatus() {
    let s = $('#cStatus');
    if (!s) {
        $('#cName').insertAdjacentHTML('afterend', '<small id="cStatus"></small>');
        s = $('#cStatus');
    }
    const c = chats[cur];
    if (!c || c.t !== 'user') { s.textContent = ''; return; }
    s.textContent = c.online ? 'آنلاین'
        : c.lastSeen ? 'آخرین بازدید ' + new Date(c.lastSeen).toLocaleString('fa-IR', { dateStyle: 'short', timeStyle: 'short' })
            : 'آفلاین';
    s.style.color = c.online ? '#22c55e' : 'gray';
}
