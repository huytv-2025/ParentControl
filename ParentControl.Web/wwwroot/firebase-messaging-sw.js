// Chạm vào thông báo thì mở màn hình cảnh báo lớn (phải đăng ký trước Firebase)
self.addEventListener("notificationclick", function (event) {
    const url = event.notification.data && event.notification.data.url;
    if (!url) return;
    event.stopImmediatePropagation();
    event.notification.close();
    event.waitUntil(clients.openWindow(url));
});

importScripts(
    "https://www.gstatic.com/firebasejs/10.13.2/firebase-app-compat.js"
);

importScripts(
    "https://www.gstatic.com/firebasejs/10.13.2/firebase-messaging-compat.js"
);


const firebaseConfig = {

    apiKey:
        "AIzaSyBalAYNvo0_i1pCyipf2Oh5JxWYrOGt5Fc",

    authDomain:
        "parentcontrol2-1067f.firebaseapp.com",

    projectId:
        "parentcontrol2-1067f",

    storageBucket:
        "parentcontrol2-1067f.firebasestorage.app",

    messagingSenderId:
        "211169573398",

    appId:
        "1:211169573398:web:eec24d0620349a19bf1337"
};


firebase.initializeApp(firebaseConfig);


const messaging =
    firebase.messaging();


messaging.onBackgroundMessage(async function (payload) {
    const data = payload.data || {};
    const title = data.title || "ParentControl";
    const body = data.body || "Bạn có một cảnh báo mới.";

    const pages = await clients.matchAll({ type: "window", includeUncontrolled: true });
    pages.filter(p => p.visibilityState === "visible")
        .forEach(p => p.postMessage({ type: "PARENTCONTROL_ALERT", title, body }));

    // iPhone yêu cầu mỗi tin đẩy đều phải hiện thông báo
    const query = new URLSearchParams({
        title, body, minutes: data.minutes || "0", sent: Date.now()
    });
    await self.registration.showNotification(title, {
        body,
        icon: "/favicon.ico",
        data: { url: "/canhbao.html?" + query }
    });
});
