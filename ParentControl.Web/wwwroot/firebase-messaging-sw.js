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


messaging.onBackgroundMessage(
    async function (payload) {

        console.log(
            "===================================="
        );

        console.log(
            "FCM BACKGROUND MESSAGE RECEIVED"
        );

        console.log(
            "PAYLOAD:",
            payload
        );

        console.log(
            "===================================="
        );


        const title =
            payload.data?.title ||
            "ParentControl";


        const body =
            payload.data?.body ||
            "Bạn có một cảnh báo mới.";


        /*
        =====================================================
        TÌM TRANG PARENTCONTROL ĐANG MỞ
        =====================================================
        */

        const windowClients =
            await clients.matchAll({
                type: "window",
                includeUncontrolled: true
            });


        console.log(
            "SỐ CLIENT ĐANG MỞ:",
            windowClients.length
        );


        /*
        =====================================================
        NẾU PARENTCONTROL ĐANG MỞ
        → GỬI MESSAGE VÀO app.js
        → app.js sẽ gọi showBigAlert()
        =====================================================
        */

        if (windowClients.length > 0) {

            for (
                const client of windowClients
            ) {

                console.log(
                    "GỬI MESSAGE ĐẾN CLIENT:",
                    client.url
                );


                client.postMessage({

                    type:
                        "PARENTCONTROL_ALERT",

                    title:
                        title,

                    body:
                        body
                });
            }


            /*
            Không gọi showNotification()
            ở trường hợp này.

            Vì chúng ta muốn popup HTML lớn.
            */

            return;
        }


        /*
        =====================================================
        KHÔNG CÓ TRANG PARENTCONTROL NÀO ĐANG MỞ
        → Dùng notification hệ thống
        =====================================================
        */

        console.log(
            "KHÔNG CÓ CLIENT → HIỆN NOTIFICATION WINDOWS"
        );


        await self.registration.showNotification(

            title,

            {

                body:
                    body,

                icon:
                    "/favicon.ico",

                badge:
                    "/favicon.ico"

            }

        );

    }
);