    const API_BASE_URL = "";
        let mediaRecorder = null;
        let audioChunks = [];
        let recordedAudioBlob = null;
        const firebaseConfig = {
                apiKey: "AIzaSyBalAYNvo0_i1pCyipf2Oh5JxWYrOGt5Fc",
                authDomain: "parentcontrol2-1067f.firebaseapp.com",
                projectId: "parentcontrol2-1067f",
                storageBucket: "parentcontrol2-1067f.firebasestorage.app",
                messagingSenderId: "211169573398",
                appId: "1:211169573398:web:eec24d0620349a19bf1337"
            };


        firebase.initializeApp(firebaseConfig);

let messaging = null;

try {
    if (
        window.isSecureContext &&
        "serviceWorker" in navigator &&
        navigator.serviceWorker &&
        "Notification" in window
    ) {
        messaging = firebase.messaging();
        console.log("✅ Firebase Messaging đã khởi tạo.");
    } else {
        console.warn(
            "⚠️ Firebase Messaging không khả dụng trên địa chỉ HTTP LAN:",
            window.location.href
        );
    }
} catch (error) {
    console.warn("⚠️ Firebase Messaging không thể khởi tạo:", error);
    messaging = null;
}


if (messaging) {
    messaging.onMessage(function (payload) {

        console.log(
            "===== FCM MESSAGE RECEIVED ====="
        );

        console.log(
            "FULL PAYLOAD:",
            payload
        );

        console.log(
            "DATA:",
            payload.data
        );

        const title =
            payload.data?.title ||
            "ParentControl";

        const body =
            payload.data?.body ||
            "Bạn có một cảnh báo mới.";

        console.log("TITLE =", title);
        console.log("BODY =", body);

        console.log(
            ">>> ĐANG GỌI showBigAlert()"
        );

        showBigAlert(
            title,
            body
        );
    });
}
else {
    console.warn(
        "⚠️ FCM onMessage không đăng ký vì Firebase Messaging không khả dụng."
    );
}
    /* =====================================================
       NHẬN MESSAGE TỪ FIREBASE SERVICE WORKER
    ===================================================== */
if ("serviceWorker" in navigator && navigator.serviceWorker) {
    navigator.serviceWorker.addEventListener(
        "message",
        function (event) {

            console.log(
                "===================================="
            );

            console.log(
                "MESSAGE TỪ SERVICE WORKER"
            );

            console.log(
                "DATA:",
                event.data
            );

            console.log(
                "===================================="
            );


            if (
                !event.data ||
                event.data.type !==
                "PARENTCONTROL_ALERT"
            ) {
                return;
            }


            const title =
                event.data.title ||
                "ParentControl";


            const body =
                event.data.body ||
                "Bạn có một cảnh báo mới.";


            console.log(
                ">>> SERVICE WORKER GỌI showBigAlert()"
            );


            showBigAlert(
                title,
                body
            );

        }
    );
} else {
    console.warn("⚠️ Service Worker không khả dụng trên trang này.");
}
        /* =====================================================
           DEVICE ID
        ===================================================== */

        function getDeviceId() {

            let deviceId =
                localStorage.getItem(
                    "parentControlDeviceId"
                );


            if (!deviceId) {

                deviceId =
                    crypto.randomUUID();

                localStorage.setItem(
                    "parentControlDeviceId",
                    deviceId
                );
            }


            return deviceId;
        }


        /* =====================================================
           PLATFORM
        ===================================================== */

        function getPlatform() {

            if (
                /iPhone|iPad|iPod/i.test(
                    navigator.userAgent
                )
            ) {
                return "iOS";
            }


            if (/Android/i.test(navigator.userAgent)) {
                return "Android";
            }

            if (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1) {
                return "iOS";
            }

            return "Windows";
        }


        /* =====================================================
           DEVICE NAME
        ===================================================== */

        function getDeviceName() {

            const platform =
                getPlatform();


            if (platform === "iOS") {

                return "iPhone";
            }

            if (platform === "Android") {
                return "Điện thoại Android";
            }


            return "Máy tính";
        }


        /* =====================================================
           ENABLE NOTIFICATION
        ===================================================== */

        const button =
            document.getElementById(
                "btnEnableNotification"
            );


        if (button) {

            button.addEventListener(
                "click",
                enableNotification
            );
        }


async function enableNotification() {

    try {
        if ("Notification" in window &&
            await Notification.requestPermission() !== "granted") {
            alert("Bạn chưa cho phép thông báo.");
            return;
        }


        if (!messaging) {
            throw new Error(
                "Firebase Messaging không khả dụng trên địa chỉ hiện tại. Hãy mở bằng HTTPS/ngrok hoặc localhost."
            );
        }

        if (!("serviceWorker" in navigator)) {
            throw new Error(
                "Trình duyệt không hỗ trợ Service Worker trên địa chỉ hiện tại."
            );
        }

        if (!("Notification" in window)) {

            alert(
                "Thiết bị này không hỗ trợ thông báo."
            );

            return;
        }


                /* ==========================================
                   SERVICE WORKER
                ========================================== */

                const registration =
                    await navigator.serviceWorker.register(
                        "/firebase-messaging-sw.js"
                    );


                console.log(
                    "Service Worker:",
                    registration
                );


                /* ==========================================
                   FCM TOKEN
                ========================================== */

                const token =
                    await messaging.getToken({

                        vapidKey:
                            "BJ6gCFdnE0j8v7gMUxpqO_w7WcOamkmDtUdrtDMbhdDnZ54cU277rpTLWOmztCdcSX5awwk0uau2h1NP3bS8ImI",

                        serviceWorkerRegistration:
                            registration
                    });


                if (!token) {

                    throw new Error(
                        "Không lấy được FCM Token."
                    );
                }


                console.log(
                    "FCM TOKEN:",
                    token
                );


                /* ==========================================
                   DEVICE INFORMATION
                ========================================== */

                const deviceId =
                    getDeviceId();

                let deviceName =
                    document.getElementById(
                        "txtDeviceName"
                    ).value.trim();

                if (!deviceName) {

                    alert(
                        "Bạn hãy nhập tên thiết bị."
                    );

                    return;
                }

                const platform =
                    getPlatform();


                console.log(
                    "DeviceId:",
                    deviceId
                );

                console.log(
                    "DeviceName:",
                    deviceName
                );

                console.log(
                    "Platform:",
                    platform
                );


                /* ==========================================
                   SAVE TOKEN
                ========================================== */

                await saveTokenToServer(
                    token,
                    deviceId,
                    deviceName,
                    platform
                );


                document.getElementById(
                    "notificationStatus"
                ).innerText =
                    "Đã đăng ký thiết bị: " +
                    deviceName;


                /* ==========================================
                   LOAD DEVICES
                ========================================== */

                await loadDevices();

            }
            catch (error) {

                console.error(
                    "Notification error:",
                    error
                );


                alert(
                    "Không thể bật thông báo:\n" +
                    error.message
                );
            }
        }


        /* =====================================================
           SAVE TOKEN TO SERVER
        ===================================================== */

        async function saveTokenToServer(
            token,
            deviceId,
            deviceName,
            platform
        ) {

            const response =
                await fetch(
                    "/api/notification/register",
                    {

                        method: "POST",

                        headers: {
                            "Content-Type":
                                "application/json"
                        },

                        body: JSON.stringify({


                            deviceId:
                                deviceId,

                            deviceName:
                                deviceName,

                            platform:
                                platform,

                            token:
                                token
                        })
                    }
                );


            const text =
                await response.text();


            console.log(
                "Register response:",
                text
            );


            if (!response.ok) {

                throw new Error(
                    "Server lỗi " +
                    response.status +
                    ": " +
                    text
                );
            }


            return JSON.parse(text);
        }


        /* =====================================================
           LOAD DEVICE LIST
        ===================================================== */

    async function loadDevices() {
        try {

            const url =
                `${API_BASE_URL}/api/notification/devices`;

            console.log("GET URL =", url);

            const response =
                await fetchWithTimeout(
                    url,
                    { method: "GET" }
                );

            console.log(
                "DEVICES HTTP STATUS =",
                response.status
            );

            // Chỉ đọc body 1 lần
            const text =
                await response.text();

            console.log(
                "DEVICES RESPONSE =",
                text
            );

            if (!response.ok) {

                throw new Error(
                    "Server trả về HTTP " +
                    response.status +
                    ": " +
                    text
                );
            }

            // Parse JSON từ text
            const devices =
                JSON.parse(text);

            console.log(
                "===== DEVICES LOADED ====="
            );

            console.log(
                "Devices =",
                devices
            );

            // Hiển thị danh sách thiết bị
            renderDevices(devices);

            // Hiển thị danh sách checkbox gửi âm thanh
            renderVoiceDeviceSelector(devices);

        }
        catch (error) {

            console.error(
                "Không tải được danh sách thiết bị:",
                error
            );
        }
    }

        /* =====================================================
           DISPLAY DEVICES
        ===================================================== */

    function renderDevices(devices) {

        const container =
            document.getElementById("deviceList");

        if (!container) {
            return;
        }

        container.innerHTML = "";

        if (!devices || devices.length === 0) {

            container.innerHTML =
                "<p>Chưa có thiết bị nào.</p>";

            return;
        }

        devices.forEach(device => {

            const div =
                document.createElement("div");

            div.className = "device-item";

            // Quan trọng:
            // để SignalR tìm đúng thiết bị
            div.setAttribute(
                "data-device-id",
                device.deviceId
            );

            div.innerHTML = `

                <div>

                    <strong>
                        ${device.deviceName}
                    </strong>

                    <br>

                    <small>
                        ${device.platform}
                    </small>

                    <br>

                    <small>
                        DeviceId:
                        ${device.deviceId}
                    </small>

                    <br>

                    <small>
                        Hoạt động:
                        ${device.lastSeen || "Chưa có"}
                    </small>

                    <!-- =====================================
                         ACTIVITY REALTIME
                    ====================================== -->

                    <div
                        class="device-activity"
                        style="
                            margin-top:15px;
                            padding:12px;
                            border-top:1px solid #ddd;
                        "
                    >
                                    <div
                        class="voice-status"
                        style="
                            margin-top:10px;
                            padding:8px;
                            font-weight:bold;
                            display:none;
                        "
                    >
                    </div>
                        <div style="
                            color:#777;
                            font-weight:bold;
                        ">
                            ⏳ Đang chờ dữ liệu hoạt động...
                        </div>

                        <div style="
                            margin-top:8px;
                        ">
                            Thời gian Web:
                        </div>

                        <div style="
                            font-size:24px;
                            font-weight:bold;
                        ">
                            00:00:00
                        </div>

                    </div>

                </div>

               <div style="margin-top:10px;">

    <button
        type="button"
        onclick="sendNotification('${device.deviceId}')">
        🔔 Gửi cảnh báo
    </button>
<button type="button" onclick="sendEmergencyAlarm('${device.deviceId}')" style="background-color: #dc2626; color: white; font-weight: bold; padding: 6px 12px; border-radius: 6px; border: none; cursor: pointer; margin-left: 6px;">
    🚨 Khẩn cấp (5x)
</button>
    <button
        type="button"
        class="btn-camera-call"
        data-device-id="${device.deviceId}"
        style="
            margin-left:8px;
            padding:6px 12px;
            cursor:pointer;
        ">
        📹 Gọi Camera
    </button>

</div>
            `;

            container.appendChild(div);

        });
    }
    function renderVoiceDeviceSelector(devices) {

        const container =
            document.getElementById("voiceDeviceList");

        if (!container) {

            console.error(
                "❌ Không tìm thấy voiceDeviceList"
            );

            return;
        }

        container.innerHTML = "";

        if (!devices || devices.length === 0) {

            container.innerHTML =
                "<p>Chưa có thiết bị nào.</p>";

            updateSelectedDeviceInfo();

            return;
        }

        console.log(
            "===== RENDER VOICE DEVICE LIST ====="
        );

        console.log(
            "Số thiết bị:",
            devices.length
        );

        devices.forEach(device => {

            const deviceId =
                device.deviceId;

            const deviceName =
                device.deviceName ||
                "Thiết bị chưa đặt tên";

            const platform =
                device.platform ||
                "";

            const div =
                document.createElement("div");

            div.style.marginBottom =
                "10px";

            div.innerHTML = `
    <div style="
        display:flex;
        align-items:center;
        gap:10px;
        padding:10px;
        border:1px solid #ddd;
        border-radius:8px;
        max-width:700px;
    ">

        <label style="
            display:flex;
            align-items:center;
            gap:10px;
            cursor:pointer;
            flex:1;
        ">

            <input
                type="checkbox"
                class="device-checkbox"
                value="${deviceId}"
            >

            <span>

                <strong>
                    ${deviceName}
                </strong>

                <br>

                <small>
                    ${platform}
                </small>

                <br>

                <small>
                    DeviceId:
                    ${deviceId}
                </small>

            </span>

        </label>

        <button
            type="button"
            class="btn-camera-call"
            data-device-id="${deviceId}"
            style="
                padding:6px 12px;
                cursor:pointer;
                white-space:nowrap;
            ">
            📹 Gọi Camera
        </button>

    </div>
`;

            container.appendChild(div);
        });

        // Gắn event cho checkbox
    
        console.log(
            "===== RENDER VOICE DEVICE SUCCESS ====="
        );


        // ==========================================
        // GẮN EVENT CHO CHECKBOX
        // ==========================================

    


        console.log(
            "===== RENDER VOICE DEVICE SUCCESS ====="
        );


        // Cập nhật số lượng khi tick checkbox
        document
            .querySelectorAll(
                ".device-checkbox"
            )
            .forEach(checkbox => {

                checkbox.addEventListener(
                    "change",
                    updateSelectedDeviceInfo
                );

            });


        updateSelectedDeviceInfo();
    }
    /* =====================================================
       CẬP NHẬT SỐ THIẾT BỊ ĐƯỢC CHỌN
    ===================================================== */

    function updateSelectedDeviceInfo() {

        const selected =
            document.querySelectorAll(
                ".device-checkbox:checked"
            );

        const info =
            document.getElementById(
                "selectedDeviceInfo"
            );

        if (info) {

            if (selected.length === 0) {

                info.innerText =
                    "Chưa chọn thiết bị nào";

            }
            else {

                info.innerText =
                    `✅ Đã chọn ${selected.length} thiết bị`;
            }
        }

        // Quan trọng
        updateVoiceSendButton();
        updatePresetVoiceSendButton();
    }

    // =====================================================
    // CHỌN ÂM THANH CÓ SẴN
    // =====================================================
    const selectSoundElement =
        document.getElementById("selectSound");

    if (selectSoundElement) {

        selectSoundElement.addEventListener(
            "change",
            updatePresetVoiceSendButton
        );
    }
    // =====================================================
    // CHỌN TẤT CẢ THIẾT BỊ
    // =====================================================

    const btnSelectAllDevices =
        document.getElementById(
            "btnSelectAllDevices"
        );


    if (btnSelectAllDevices) {

        btnSelectAllDevices.addEventListener(
            "click",
            function () {

                const checkboxes =
                    document.querySelectorAll(
                        ".device-checkbox"
                    );


                checkboxes.forEach(
                    checkbox => {

                        checkbox.checked = true;

                    }
                );


                updateSelectedDeviceInfo();

            }
        );
    }
    // =====================================================
    // BỎ CHỌN TẤT CẢ THIẾT BỊ
    // =====================================================

    const btnUnselectAllDevices =
        document.getElementById(
            "btnUnselectAllDevices"
        );


    if (btnUnselectAllDevices) {

        btnUnselectAllDevices.addEventListener(
            "click",
            function () {

                const checkboxes =
                    document.querySelectorAll(
                        ".device-checkbox"
                    );


                checkboxes.forEach(
                    checkbox => {

                        checkbox.checked = false;

                    }
                );


                updateSelectedDeviceInfo();

            }
        );
    }
    // =====================================================
    // CẬP NHẬT NÚT GỬI ÂM THANH CÓ SẴN
    // =====================================================

    function updatePresetVoiceSendButton() {

        const button =
            document.getElementById(
                "btnSendPresetVoice"
            );

        const selectSound =
            document.getElementById(
                "selectSound"
            );

        if (!button || !selectSound) {
            return;
        }

        // Có thiết bị được chọn?
        const selectedDevices =
            document.querySelectorAll(
                ".device-checkbox:checked"
            );

        const hasDevice =
            selectedDevices.length > 0;

        // Có chọn âm thanh?
        const hasSound =
            selectSound.value !== "";

        // Chỉ bật khi có CẢ thiết bị và âm thanh
        button.disabled =
            !(hasDevice && hasSound);

        console.log(
            "===== PRESET VOICE BUTTON ====="
        );

        console.log(
            "Có thiết bị:",
            hasDevice
        );

        console.log(
            "Có âm thanh:",
            hasSound
        );

        console.log(
            "Button disabled:",
            button.disabled
        );
    }
    // =====================================================
    // GỬI ÂM THANH CÓ SẴN
    // =====================================================

    async function sendPresetVoice() {

        console.log("====================================");
        console.log("===== SEND PRESET VOICE START =====");
        console.log("====================================");

        const selectSound =
            document.getElementById("selectSound");

        const status =
            document.getElementById("presetVoiceStatus");

        if (!selectSound) {

            console.error(
                "❌ Không tìm thấy selectSound"
            );

            return;
        }

        const audioUrl =
            selectSound.value.trim();

        if (!audioUrl) {
            alert("Bạn chưa chọn âm thanh.");
            return;
        }

    
        // ==========================================
        // LẤY CÁC THIẾT BỊ ĐƯỢC CHỌN
        // ==========================================

        const selectedDevices =
            Array.from(
                document.querySelectorAll(
                    ".device-checkbox:checked"
                )
            ).map(
                checkbox => checkbox.value
            );


        console.log(
            "AudioUrl =",
            audioUrl
        );

        console.log(
            "Selected devices =",
            selectedDevices
        );


        if (selectedDevices.length === 0) {

            alert(
                "Bạn chưa chọn thiết bị nhận âm thanh."
            );

            return;
        }


        const button =
            document.getElementById(
                "btnSendPresetVoice"
            );


        try {

            if (button) {

                button.disabled = true;

                button.classList.add(
                    "sending"
                );

                button.innerText =
                    "🔄 Đang gửi âm thanh...";
            }


            if (status) {

                status.innerText =
                    "⏳ Đang gửi âm thanh...";

            }


            // ==========================================
            // GỬI ĐẾN TỪNG THIẾT BỊ
            // ==========================================

            for (
                const deviceId of selectedDevices
            ) {

                console.log(
                    "===== GỬI ÂM THANH ====="
                );

                console.log(
                    "DeviceId =",
                    deviceId
                );

                console.log(
                    "AudioUrl =",
                    audioUrl
                );

                const durationMinutes =
                    getDurationMinutes();

                console.log(
                    "DurationMinutes =",
                    durationMinutes
                );
                const response =
                    await fetch(
                        `${API_BASE_URL}/api/notification/voice-send`,
                        {

                            method: "POST",

                            headers: {
                                "Content-Type":
                                    "application/json"
                            },

                            body: JSON.stringify({
                                deviceId: deviceId,
                                title: "🔊 ParentControl",
                                body: "Bạn có một cảnh báo âm thanh.",
                                soundId: audioUrl,
                                audioUrl: audioUrl,
                                durationMinutes: durationMinutes
                            })
                        }
                    );


                const text =
                    await response.text();


                console.log(
                    "Voice send response =",
                    text
                );


                if (!response.ok) {

                    throw new Error(
                        "Server trả về HTTP " +
                        response.status +
                        ": " +
                        text
                    );
                }
            }


            // ==========================================
            // THÀNH CÔNG
            // ==========================================

            if (status) {

                status.innerText =
                    "📤 Đã gửi yêu cầu đến máy nhận. Đang chờ máy xác nhận...";
            }


            alert(
                "✅ Đã gửi âm thanh đến " +
                selectedDevices.length +
                " thiết bị."
            );

        }
        catch (error) {

            console.error(
                "===== SEND PRESET VOICE ERROR ====="
            );

            console.error(
                error
            );


            if (status) {

                status.innerText =
                    "❌ Gửi âm thanh thất bại.";

            }


            alert(
                "Không gửi được âm thanh:\n" +
                error.message
            );

        }
        finally {

            if (button) {

                button.classList.remove(
                    "sending"
                );

                button.innerText =
                    "🔊 Gửi âm thanh";
            }

            updatePresetVoiceSendButton();
        }
    }
    // =====================================================
    // NÚT GỬI ÂM THANH CÓ SẴN
    // =====================================================

    const btnSendPresetVoice =
        document.getElementById(
            "btnSendPresetVoice"
        );

    if (btnSendPresetVoice) {

        btnSendPresetVoice.addEventListener(
            "click",
            sendPresetVoice
        );

        console.log(
            "===== PRESET VOICE BUTTON READY ====="
        );

    }
    else {

        console.error(
            "❌ Không tìm thấy btnSendPresetVoice"
        );

    }
    // =====================================================
    // LẤY THỜI GIAN ĐẾM NGƯỢC DÙNG CHUNG
    // =====================================================

    function getDurationMinutes() {

        const input =
            document.getElementById(
                "txtDurationMinutes"
            );

        if (!input) {

            console.log(
                "Không tìm thấy txtDurationMinutes -> dùng 0"
            );

            return 0;
        }

        let durationMinutes =
            parseInt(
                input.value,
                10
            );

        if (isNaN(durationMinutes) ||
            durationMinutes < 0) {

            durationMinutes = 0;
        }

        console.log(
            "DurationMinutes =",
            durationMinutes
        );

        return durationMinutes;
    }
        /* =====================================================
           SEND NOTIFICATION
        ===================================================== */
    function updateVoiceSendButton() {

        const btn =
            document.getElementById(
                "btnSendVoiceAlert"
            );

        if (!btn) {
            return;
        }

        // Có thiết bị được chọn?
        const selectedDevices =
            document.querySelectorAll(
                ".device-checkbox:checked"
            );

        const hasDevice =
            selectedDevices.length > 0;

        // Đã ghi âm xong?
        const hasRecording =
            recordedAudioBlob !== null;

        // Chỉ cho gửi khi CẢ HAI đều có
        btn.disabled =
            !(hasDevice && hasRecording);

        console.log(
            "===== VOICE SEND BUTTON ====="
        );

        console.log(
            "Có thiết bị:",
            hasDevice
        );

        console.log(
            "Có ghi âm:",
            hasRecording
        );

        console.log(
            "Button disabled:",
            btn.disabled
        );
    }
    async function sendNotification(deviceId) {

        const body = prompt(
            "Nhập nội dung cảnh báo:"
        );

        if (!body) {
            return;
        }

        // ==========================================
        // LẤY THỜI GIAN ĐẾM NGƯỢC
        // ==========================================

        const durationMinutes =
            getDurationMinutes();

        console.log("====================================");
        console.log("===== SEND NOTIFICATION START =====");
        console.log("DeviceId =", deviceId);
        console.log("Body =", body);
        console.log(
            "DurationMinutes =",
            durationMinutes
        );
        console.log(
            "POST /api/notification/send"
        );
        console.log("====================================");

        try {

            const response = await fetch(
                `${API_BASE_URL}/api/notification/send`,
                {
                    method: "POST",

                    headers: {
                        "Content-Type":
                            "application/json"
                    },

                    body: JSON.stringify({

                        deviceId:
                            deviceId,

                        title:
                            "⚠️ ParentControl",

                        body:
                            body,

                        durationMinutes:
                            durationMinutes
                    })
                }
            );

            console.log(
                "===== NOTIFICATION API RESPONSE ====="
            );

            console.log(
                "Status =",
                response.status
            );

            console.log(
                "OK =",
                response.ok
            );

            const text =
                await response.text();

            console.log(
                "Response =",
                text
            );

            if (!response.ok) {

                alert(
                    "Gửi thất bại:\n" +
                    text
                );

                return;
            }

            let result;

            try {

                result =
                    JSON.parse(text);

            }
            catch (parseError) {

                console.error(
                    "Không parse được JSON:",
                    parseError
                );

                alert(
                    "Server trả về dữ liệu không hợp lệ:\n" +
                    text
                );

                return;
            }

            alert(
                "Đã gửi thành công đến: " +
                result.deviceName
            );

        }
        catch (error) {

            console.error(
                "===== SEND ERROR =====",
                error
            );

            alert(
                "Lỗi gửi cảnh báo:\n" +
                error.message
            );
        }
    }
        /* =====================================================
           LOAD DEVICE LIST WHEN PAGE OPENS
        ===================================================== */

        document.addEventListener(
            "DOMContentLoaded",
            function () {

                loadDevices();

            }
    );
    // =====================================================
    // ĐỌC CẢNH BÁO BẰNG GIỌNG NÓI
    // =====================================================

    let currentSpeech = null;

    function speakAlert(title, body) {

        if (!("speechSynthesis" in window)) {

            console.error(
                "Thiết bị không hỗ trợ đọc văn bản."
            );

            return;
        }

        // Dừng câu đang đọc
        window.speechSynthesis.cancel();

        const text =
            title + ". " + body;

        const utterance =
            new SpeechSynthesisUtterance(text);

        utterance.lang = "vi-VN";

        utterance.rate = 0.9;

        utterance.pitch = 1;

        utterance.volume = 1;

        currentSpeech = utterance;

        window.speechSynthesis.speak(
            utterance
        );
    }
    // =====================================================
    // HIỂN THỊ POPUP CẢNH BÁO
    // =====================================================

   function showBigAlert(title, body) {
    let overlay = document.getElementById("alertOverlay");
    let titleElement = document.getElementById("alertTitle");
    let bodyElement = document.getElementById("alertBody");

    if (!overlay) {
        overlay = document.createElement("div");
        overlay.id = "alertOverlay";
        overlay.style.cssText = `
            position: fixed; inset: 0; z-index: 999999;
            background: rgba(185, 28, 28, 0.96); color: #fff;
            display: flex; flex-direction: column; align-items: center; justify-content: center;
            text-align: center; padding: 24px; font-family: sans-serif;
        `;
        overlay.innerHTML = `
            <div style="font-size: 56px; margin-bottom: 12px;">🚨</div>
            <h1 id="alertTitle" style="font-size: 28px; font-weight: bold; margin-bottom: 12px;"></h1>
            <p id="alertBody" style="font-size: 20px; margin-bottom: 28px;"></p>
            <button type="button" onclick="document.getElementById('alertOverlay').style.display='none'" 
                style="padding: 12px 32px; font-size: 18px; font-weight: bold; border: none; border-radius: 8px; background: #fff; color: #b91c1c; cursor: pointer;">
                ĐÃ HIỂU
            </button>
        `;
        document.body.appendChild(overlay);

        titleElement = document.getElementById("alertTitle");
        bodyElement = document.getElementById("alertBody");
    }

    const finalTitle = title || "ParentControl";
    const finalBody = body || "Bạn có một cảnh báo mới.";

    if (titleElement) titleElement.innerText = finalTitle;
    if (bodyElement) bodyElement.innerText = finalBody;

    // Hiện popup toàn màn hình
    overlay.style.display = "flex";

    // Tự động đọc (giữ nguyên tính năng cũ của bạn)
    if (typeof speakAlert === "function") {
        speakAlert(finalTitle, finalBody);
    }
}

    // =====================================================
    // NÚT ĐỌC THÔNG BÁO
    // =====================================================

    const btnReadAlert =
        document.getElementById("btnReadAlert");

    if (btnReadAlert) {

        btnReadAlert.addEventListener(
            "click",
            function () {

                const title =
                    document.getElementById(
                        "alertTitle"
                    )?.innerText || "ParentControl";


                const body =
                    document.getElementById(
                        "alertBody"
                    )?.innerText || "";


                speakAlert(
                    title,
                    body
                );
            }
        );
    }
    // =====================================================
    // NÚT DỪNG ĐỌC
    // =====================================================

    const btnStopRead =
        document.getElementById("btnStopRead");

    if (btnStopRead) {

        btnStopRead.addEventListener(
            "click",
            function () {

                window.speechSynthesis.cancel();

            }
        );
    }
    // =====================================================
    // NÚT ĐÓNG POPUP
    // =====================================================

    const btnCloseAlert =
        document.getElementById("btnCloseAlert");

    if (btnCloseAlert) {

        btnCloseAlert.addEventListener(
            "click",
            function () {

                window.speechSynthesis.cancel();


                const overlay =
                    document.getElementById(
                        "alertOverlay"
                    );


                if (overlay) {

                    overlay.style.display =
                        "none";

                }

            }
        );
    }
    // =====================================================
    // SIGNALR - DEVICE ACTIVITY REALTIME
    // =====================================================

    const activityConnection =
        new signalR.HubConnectionBuilder()
            .withUrl("/notificationHub")
            .withAutomaticReconnect()
            .build();

    // =====================================================
    // MÁY NHẬN ĐÃ NHẬN ÂM THANH
    // =====================================================

    activityConnection.on(
        "DeviceVoiceReceived",
        function (deviceId, soundId) {

            console.log(
                "===================================="
            );

            console.log(
                "📥 MÁY NHẬN ĐÃ NHẬN ÂM THANH"
            );

            console.log(
                "DeviceId =",
                deviceId
            );

            console.log(
                "SoundId =",
                soundId
            );

            console.log(
                "===================================="
            );

            showVoiceSendingStatus(
                deviceId,
                "📥 Đã nhận âm thanh"
            );
        }
    );
    activityConnection.on(
        "DeviceVoicePlaybackAcknowledged",
        function (
            deviceId,
            soundId,
            playedSuccessfully
        ) {

            console.log(
                "===================================="
            );

            console.log(
                "===== VOICE PLAYBACK ACK ====="
            );

            console.log(
                "DeviceId =",
                deviceId
            );

            console.log(
                "SoundId =",
                soundId
            );

            console.log(
                "PlayedSuccessfully =",
                playedSuccessfully
            );

            console.log(
                "===================================="
            );

            const deviceElement =
                document.querySelector(
                    `[data-device-id="${deviceId}"]`
                );

            if (!deviceElement) {

                console.log(
                    "Không tìm thấy thiết bị:",
                    deviceId
                );

                return;
            }

            let status =
                deviceElement.querySelector(
                    ".voice-status"
                );

            if (!status) {

                status =
                    document.createElement("div");

                status.className =
                    "voice-status";

                status.style.marginTop =
                    "10px";

                status.style.padding =
                    "8px";

                status.style.fontWeight =
                    "bold";

                deviceElement.appendChild(
                    status
                );
            }

            if (playedSuccessfully) {

                status.innerText =
                    "✅ Máy đã nhận và phát xong âm thanh";

            }
            else {

                status.innerText =
                    "❌ Máy đã nhận nhưng không phát được âm thanh";
            }

            status.style.display = "block";
        }
    );

    // =====================================================
    // MÁY NHẬN ĐÃ PHÁT XONG
    // =====================================================

    activityConnection.on(
        "DeviceVoicePlayed",
        function (deviceId, soundId) {

            console.log(
                "===================================="
            );

            console.log(
                "✅ MÁY NHẬN ĐÃ PHÁT XONG"
            );

            console.log(
                "DeviceId =",
                deviceId
            );

            console.log(
                "SoundId =",
                soundId
            );

            console.log(
                "===================================="
            );

            showVoiceSendingStatus(
                deviceId,
                "✅ Đã phát xong"
            );
        }
    );
    activityConnection.on(
        "DeviceActivityUpdated",
        function (
            deviceId,
            isBrowserActive,
            browserName,
            applicationName,
            windowTitle,
            usageSeconds
        ) {

            console.log(
                "===== DEVICE ACTIVITY UPDATED ====="
            );

            console.log("DeviceId =", deviceId);
            console.log("IsBrowserActive =", isBrowserActive);
            console.log("Browser =", browserName);
            console.log("Application =", applicationName);
            console.log("WindowTitle =", windowTitle);
            console.log("UsageSeconds =", usageSeconds);


            updateDeviceActivity(
                deviceId,
                isBrowserActive,
                browserName,
                applicationName,
                windowTitle,
                usageSeconds
            );
        }
    );

// ======================================================
// WEBRTC - NHẬN ANSWER TỪ AGENT
// ======================================================

// ======================================================
// WEBRTC - NHẬN ICE CANDIDATE TỪ AGENT
// ======================================================
// ======================================================


activityConnection.on(
    "ReceiveWebRtcAnswer",
    async function (deviceId, answer) {

        console.log("====================================");
        console.log("📥 NHẬN WEBRTC ANSWER TỪ AGENT");
        console.log("DeviceId =", deviceId);
        console.log("Answer =", answer);
        console.log("====================================");

        try {

            if (
                webRtcDeviceId &&
                deviceId !== webRtcDeviceId
            ) {

                console.warn(
                    "⚠️ Answer không thuộc thiết bị đang gọi."
                );

                return;
            }

            if (!webRtcConnection) {

                console.error(
                    "❌ webRtcConnection chưa tồn tại."
                );

                return;
            }

            if (!answer) {

                console.error(
                    "❌ Agent trả về Answer rỗng."
                );

                return;
            }

            console.log(
                "Answer type =",
                answer.type
            );

            console.log(
                "Answer SDP =",
                answer.sdp
            );

            await webRtcConnection.setRemoteDescription(
                new RTCSessionDescription({
                    type: answer.type,
                    sdp: answer.sdp
                })
            );

            console.log(
                "✅ ĐÃ SET REMOTE DESCRIPTION"
            );

            const status =
                document.getElementById(
                    "webRtcStatus"
                );

            if (status) {

                status.innerText =
                    "📹 Đã nhận phản hồi từ Agent — đang kết nối Camera...";
            }

        }
        catch (error) {

            console.error(
                "❌ WEBRTC SET ANSWER ERROR",
                error
            );

            const status =
                document.getElementById(
                    "webRtcStatus"
                );

            if (status) {

                status.innerText =
                    "❌ Không xử lý được Answer từ Agent: " +
                    error.message;
            }
        }
    }
);
activityConnection.on(
    "ReceiveWebRtcIceCandidate",
    async function (deviceId, candidate) {

        console.log(
            "===================================="
        );

        console.log(
            "📥 NHẬN ICE CANDIDATE TỪ AGENT"
        );

        console.log(
            "DeviceId =",
            deviceId
        );

        console.log(
            "Candidate =",
            candidate
        );

        console.log(
            "===================================="
        );

        try {

            if (
                webRtcDeviceId &&
                deviceId !== webRtcDeviceId
            ) {

                console.warn(
                    "⚠️ ICE không thuộc thiết bị đang gọi."
                );

                return;
            }

            if (!webRtcConnection) {

                console.error(
                    "❌ webRtcConnection chưa tồn tại."
                );

                return;
            }

            if (!candidate) {

                console.warn(
                    "⚠️ Agent gửi ICE Candidate rỗng."
                );

                return;
            }

            await webRtcConnection.addIceCandidate(
                new RTCIceCandidate({
                    candidate:
                        candidate.candidate,

                    sdpMid:
                        candidate.sdpMid,

                    sdpMLineIndex:
                        candidate.sdpMLineIndex,

                    usernameFragment:
                        candidate.usernameFragment
                })
            );

            console.log(
                "✅ ĐÃ THÊM ICE CANDIDATE TỪ AGENT"
            );

        }
        catch (error) {

            console.error(
                "❌ LỖI ADD ICE CANDIDATE:",
                error
            );

        }
    }
);
    activityConnection.start()
        .then(function () {

            console.log(
                "===== WEB ACTIVITY SIGNALR CONNECTED ====="
            );

        })
        .catch(function (error) {

            console.error(
                "Activity SignalR error:",
                error
            );
        });
    function updateDeviceActivity(
        deviceId,
        isBrowserActive,
        browserName,
        applicationName,
        windowTitle,
        usageSeconds
    ) {
        const deviceElement =
            document.querySelector(
                `[data-device-id="${deviceId}"]`
            );

        if (!deviceElement) {

            console.log(
                "Không tìm thấy device trên Web:",
                deviceId
            );

            return;
        }


        const activityElement =
            deviceElement.querySelector(
                ".device-activity"
            );

        if (!activityElement)
            return;


        const time =
            formatUsageTime(usageSeconds);


        if (isBrowserActive) {

            activityElement.innerHTML = `

                <div style="color: green; font-weight: bold;">
                    🟢 ${browserName} đang được sử dụng
                </div>

                <div>
                    Ứng dụng:
                    ${applicationName || browserName}
                </div>

                <div>
                    Cửa sổ:
                    ${windowTitle || "Không xác định"}
                </div>

                <div style="margin-top:8px;">
                    Thời gian Web:
                </div>

                <div style="
                    font-size:24px;
                    font-weight:bold;
                ">
                    ${time}
                </div>
            `;
        }
        else {

            activityElement.innerHTML = `

                <div style="
                    color: #777;
                    font-weight: bold;
                ">
                    ⏸ Đang tạm dừng
                </div>

                <div>
                    Ứng dụng:
                    ${applicationName || "Không xác định"}
                </div>

                <div style="margin-top:8px;">
                    Thời gian Web:
                </div>

                <div style="
                    font-size:24px;
                    font-weight:bold;
                ">
                    ${time}
                </div>
            `;
        }
    }
    function formatUsageTime(totalSeconds) {

        const hours =
            Math.floor(totalSeconds / 3600);

        const minutes =
            Math.floor(
                (totalSeconds % 3600) / 60
            );

        const seconds =
            totalSeconds % 60;


        return (
            String(hours).padStart(2, "0") +
            ":" +
            String(minutes).padStart(2, "0") +
            ":" +
            String(seconds).padStart(2, "0")
        );
    }
    

    const btnStartRecord =
        document.getElementById("btnStartRecord");

    const btnStopRecord =
        document.getElementById("btnStopRecord");

    const recordStatus =
        document.getElementById("recordStatus");

    const audioPreview =
        document.getElementById("audioPreview");


if (btnStartRecord) {

    btnStartRecord.addEventListener(
        "click",
        async function () {

            try {

                const stream =
                    await navigator.mediaDevices
                        .getUserMedia({
                            audio: true
                        });

                audioChunks = [];
                recordedAudioBlob = null;

                mediaRecorder =
                    new MediaRecorder(stream);

                mediaRecorder.ondataavailable =
                    function (event) {

                        if (event.data.size > 0) {

                            audioChunks.push(
                                event.data
                            );

                        }
                    };

                mediaRecorder.onstop =
                    function () {

                        recordedAudioBlob =
                            new Blob(
                                audioChunks,
                                {
                                    type:
                                        "audio/webm"
                                }
                            );

                        const audioUrl =
                            URL.createObjectURL(
                                recordedAudioBlob
                            );

                        if (audioPreview) {

                            audioPreview.src =
                                audioUrl;

                            audioPreview.style.display =
                                "block";
                        }

                        if (recordStatus) {

                            recordStatus.innerText =
                                "Đã ghi âm xong";
                        }

                        stream.getTracks()
                            .forEach(track =>
                                track.stop()
                            );
                    };

                mediaRecorder.start();

                btnStartRecord.disabled =
                    true;

                if (btnStopRecord) {

                    btnStopRecord.disabled =
                        false;
                }

                if (recordStatus) {

                    recordStatus.innerText =
                        "🔴 Đang ghi âm...";
                }

            }
            catch (error) {

                console.error(error);

                if (recordStatus) {

                    recordStatus.innerText =
                        "Không thể sử dụng microphone";
                }
            }
        }
    );
}


if (btnStopRecord) {

    btnStopRecord.addEventListener(
        "click",
        function () {

            if (
                mediaRecorder &&
                mediaRecorder.state === "recording"
            ) {

                mediaRecorder.stop();

                if (btnStartRecord) {

                    btnStartRecord.disabled =
                        false;
                }

                btnStopRecord.disabled =
                    true;
            }
        }
    );
}
    async function uploadVoice() {

        if (!recordedAudioBlob) {

            alert("Bạn chưa ghi âm.");

            return null;
        }

        try {

            const formData = new FormData();

            formData.append(
                "file",
                recordedAudioBlob,
                "voice.webm"
            );

            console.log(
                "===== BẮT ĐẦU UPLOAD VOICE ====="
            );

            const response =
                await fetch(
                    "/api/voice/upload",
                    {
                        method: "POST",
                        body: formData
                    }
                );

            const text =
                await response.text();

            console.log(
                "Upload response:",
                text
            );

            if (!response.ok) {

                throw new Error(
                    "Upload voice failed: " +
                    response.status +
                    " " +
                    text
                );
            }

            const result =
                JSON.parse(text);

            console.log(
                "AudioUrl =",
                result.audioUrl
            );

            return result.audioUrl;

        }
        catch (error) {

            console.error(
                "===== VOICE UPLOAD ERROR ====="
            );

            console.error(error);

            alert(
                "Không upload được giọng nói:\n" +
                error.message
            );

            return null;
        }
    }
    // =====================================================
    // GỬI CẢNH BÁO GHI ÂM
    // =====================================================

    async function sendVoiceAlert() {

        console.log(
            "===================================="
        );

        console.log(
            "===== SEND VOICE ALERT START ====="
        );


        // ==========================================
        // KIỂM TRA AUDIO
        // ==========================================

        if (!recordedAudioBlob) {

            alert(
                "Bạn chưa ghi âm."
            );

            return;
        }


        // ==========================================
        // LẤY THIẾT BỊ ĐƯỢC CHỌN
        // ==========================================

        const selectedDevices =
            Array.from(
                document.querySelectorAll(
                    ".device-checkbox:checked"
                )
            ).map(
                checkbox => checkbox.value
            );


        console.log(
            "Selected devices =",
            selectedDevices
        );


        if (selectedDevices.length === 0) {

            alert(
                "Bạn chưa chọn thiết bị nhận cảnh báo."
            );

            return;
        }


        const status =
            document.getElementById(
                "voiceSendStatus"
            );


        const button =
            document.getElementById(
                "btnSendVoiceAlert"
            );


        try {

            // ==========================================
            // KHÓA NÚT TRONG KHI GỬI
            // ==========================================

            if (button) {

                button.disabled = true;

            }


            if (status) {

                status.innerText =
                    "⏳ Đang upload file ghi âm...";

            }


            // ==========================================
            // UPLOAD AUDIO
            // ==========================================

            const audioUrl =
                await uploadVoice();


            console.log(
                "AudioUrl =",
                audioUrl
            );


            if (!audioUrl) {

                if (status) {

                    status.innerText =
                        "❌ Không upload được file.";

                }

                return;
            }


            // ==========================================
            // GỬI ĐẾN TỪNG THIẾT BỊ
            // ==========================================

            for (
                const deviceId of selectedDevices
            ) {

                console.log(
                    "===== GỬI VOICE ĐẾN ====="
                );

                console.log(
                    "DeviceId =",
                    deviceId
                );


                if (status) {

                    status.innerText =
                        "⏳ Đang gửi đến thiết bị...";

                }
                const durationMinutes =
                    getDurationMinutes();

                console.log(
                    "DurationMinutes =",
                    durationMinutes
                );

                const response =
                    await fetch(
                        "/api/notification/voice-send",
                        {
                            method: "POST",

                            headers: {
                                "Content-Type":
                                    "application/json"
                            },

                            body: JSON.stringify({

                                deviceId:
                                    deviceId,

                                title:
                                    "🔊 ParentControl",

                                body:
                                    "Bạn có một cảnh báo ghi âm.",

                                soundId:
                                    audioUrl,

                                durationMinutes:
                                    durationMinutes
                            })
                        }
                    );


                const text =
                    await response.text();


                console.log(
                    "Voice send response =",
                    text
                );


                if (!response.ok) {

                    throw new Error(
                        "Server trả về HTTP " +
                        response.status +
                        ": " +
                        text
                    );
                }
            }


            // ==========================================
            // THÀNH CÔNG
            // ==========================================

            if (status) {

                status.innerText =
                    "✅ Đã gửi cảnh báo ghi âm thành công.";

            }


            alert(
                "✅ Đã gửi cảnh báo ghi âm đến " +
                selectedDevices.length +
                " thiết bị."
            );


        }
        catch (error) {

            console.error(
                "===== SEND VOICE ALERT ERROR ====="
            );

            console.error(
                error
            );


            if (status) {

                status.innerText =
                    "❌ Gửi cảnh báo ghi âm thất bại.";

            }


            alert(
                "Không gửi được cảnh báo ghi âm:\n" +
                error.message
            );

        }
        finally {

            // ==========================================
            // CẬP NHẬT LẠI NÚT
            // ==========================================

            updateVoiceSendButton();

        }
    }
    // =====================================================
    // NÚT GỬI CẢNH BÁO GHI ÂM
    // =====================================================

    const btnSendVoiceAlert =
        document.getElementById(
            "btnSendVoiceAlert"
        );

    if (btnSendVoiceAlert) {

        btnSendVoiceAlert.addEventListener(
            "click",
            sendVoiceAlert
        );

        console.log(
            "===== VOICE SEND BUTTON READY ====="
        );
    }
    else {

        console.error(
            "❌ Không tìm thấy btnSendVoiceAlert"
        );
    }


       

            updatePresetVoiceSendButton();

    

    // =====================================================
    // HIỂN THỊ TRẠNG THÁI GỬI ÂM THANH
    // =====================================================

    function showVoiceSendingStatus(
        deviceId,
        message
    ) {

        const status =
            document.getElementById(
                "voiceSendingStatus"
            );

        if (!status) {
            return;
        }


        status.style.display = "block";

        status.innerText =
            message +
            " - " +
            deviceId;


        // Nếu đã hoàn thành thì bỏ hiệu ứng
        if (
            message.includes("Đã phát xong")
        ) {

            status.classList.remove(
                "voice-sending-blink"
            );

            return;
        }


        // Các trạng thái đang xử lý
        status.classList.add(
            "voice-sending-blink"
        );
    }
    // =====================================================
    // HIỂN THỊ TRẠNG THÁI GỬI ÂM THANH
    // =====================================================


    async function fetchWithTimeout(url, options = {}, timeout = 30000) {

        const controller = new AbortController();

        const timer = setTimeout(() => {
            controller.abort();
        }, timeout);

        try {

            console.log("REQUEST URL =", url);

            const response = await fetch(url, {
                ...options,
                signal: controller.signal
            });

            console.log("HTTP STATUS =", response.status);

            return response;

        }
        catch (error) {

            if (error.name === "AbortError") {
                throw new Error(
                    "Request quá 30 giây nhưng server chưa phản hồi."
                );
            }

            throw error;

        }
        finally {

            clearTimeout(timer);

        }
}
// ======================================================
// WEBRTC CAMERA CALL
// ======================================================

let webRtcConnection = null;
let webRtcLocalStream = null;
let webRtcRemoteStream = null;
let webRtcCallId = null;
let webRtcDeviceId = null;

const webRtcConfiguration = {
    iceServers: [
        {
            urls: "stun:stun.l.google.com:19302"
        }
    ]
};
// ======================================================
// WEBRTC - LẤY CAMERA + MICROPHONE CỦA WEB
// ======================================================

async function startWebRtcLocalMedia() {

    console.log("====================================");
    console.log("===== WEBRTC START LOCAL MEDIA =====");
    console.log("====================================");

    const localVideo =
        document.getElementById("webRtcLocalVideo");

    const panel =
        document.getElementById("webRtcPanel");

    const status =
        document.getElementById("webRtcStatus");

    const micStatus =
        document.getElementById("webRtcMicStatus");

    const cameraStatus =
        document.getElementById("webRtcCameraStatus");


    if (!navigator.mediaDevices ||
        !navigator.mediaDevices.getUserMedia) {

        throw new Error(
            "Trình duyệt không hỗ trợ Camera/Microphone."
        );
    }


    if (status) {

        status.innerText =
            "📹 Đang xin quyền Camera và Microphone...";
    }


    console.log(
        "Đang gọi navigator.mediaDevices.getUserMedia()..."
    );


    const stream =
        await navigator.mediaDevices.getUserMedia({
            video: true,
            audio: true
        });


    console.log(
        "✅ Đã lấy được Camera + Microphone"
    );


    console.log(
        "Video tracks =",
        stream.getVideoTracks().length
    );


    console.log(
        "Audio tracks =",
        stream.getAudioTracks().length
    );


    webRtcLocalStream = stream;


    if (localVideo) {

        localVideo.srcObject =
            stream;

        localVideo.muted = true;

        localVideo.autoplay = true;

        localVideo.playsInline = true;


        try {

            await localVideo.play();

        }
        catch (error) {

            console.warn(
                "Không tự play local video:",
                error
            );
        }
    }


    if (panel) {

        panel.style.display =
            "block";
    }


    const videoTracks =
        stream.getVideoTracks();

    const audioTracks =
        stream.getAudioTracks();


    if (cameraStatus) {

        cameraStatus.innerText =
            videoTracks.length > 0
                ? "📹 Camera: ĐANG BẬT"
                : "📹 Camera: Không có";
    }


    if (micStatus) {

        micStatus.innerText =
            audioTracks.length > 0
                ? "🎤 Microphone: ĐANG BẬT"
                : "🎤 Microphone: Không có";
    }


    if (status) {

        status.innerText =
            "✅ Camera và Microphone đã bật.";
    }


    return stream;
}
// ======================================================
// WEBRTC - BẮT ĐẦU CUỘC GỌI
// ======================================================


// ======================================================
// WEBRTC - BẮT ĐẦU CUỘC GỌI
// ======================================================

async function startWebRtcCall(deviceId) {

    console.log("====================================");
    console.log("===== START WEBRTC CALL =====");
    console.log("DeviceId =", deviceId);
    console.log("====================================");


    try {

        if (!deviceId) {

            throw new Error(
                "Không xác định được DeviceId."
            );
        }


        webRtcDeviceId =
            deviceId;


        const status =
            document.getElementById(
                "webRtcStatus"
            );


        if (status) {

            status.innerText =
                "📹 Đang kết nối với " +
                deviceId +
                "...";
        }


        // ==========================================
        // 1. LẤY CAMERA + MICROPHONE
        // ==========================================

        await startWebRtcLocalMedia();


        // ==========================================
        // 2. TẠO PEER CONNECTION
        // ==========================================

        webRtcConnection =
            new RTCPeerConnection(
                webRtcConfiguration
            );


        console.log(
            "✅ RTCPeerConnection đã tạo"
        );


        // ==========================================
        // 3. THÊM CAMERA + MICROPHONE
        // ==========================================

        webRtcLocalStream
            .getTracks()
            .forEach(track => {

                console.log(
                    "Add local track:",
                    track.kind
                );


                webRtcConnection.addTrack(
                    track,
                    webRtcLocalStream
                );

            });


        // ==========================================
        // 4. NHẬN CAMERA/MIC TỪ AGENT
        // ==========================================

        webRtcConnection.ontrack =
            function (event) {

                console.log(
                    "===== WEBRTC REMOTE TRACK ====="
                );


                console.log(
                    "Track kind =",
                    event.track.kind
                );


                if (!webRtcRemoteStream) {

                    webRtcRemoteStream =
                        new MediaStream();
                }


                webRtcRemoteStream.addTrack(
                    event.track
                );


                const remoteVideo =
                    document.getElementById(
                        "webRtcRemoteVideo"
                    );


                if (remoteVideo) {

                    remoteVideo.srcObject =
                        webRtcRemoteStream;

                    remoteVideo.autoplay = true;

                    remoteVideo.playsInline = true;


                    remoteVideo.play()
                        .catch(error => {

                            console.warn(
                                "Remote video play:",
                                error
                            );

                        });
                }
            };


        // ==========================================
        // 5. ICE CANDIDATE
        // ==========================================

        webRtcConnection.onicecandidate = function (event) {

            if (!event.candidate) {

                console.log(
                    "✅ ICE gathering hoàn tất."
                );

                return;
            }

            console.log(
                "📤 GỬI ICE CANDIDATE SANG AGENT"
            );

            console.log(
                "DeviceId =",
                webRtcDeviceId
            );

            console.log(
                "Candidate =",
                event.candidate
            );

            activityConnection.invoke(
                "SendWebRtcIceCandidate",
                webRtcDeviceId,
                {
                    candidate: event.candidate.candidate,
                    sdpMid: event.candidate.sdpMid,
                    sdpMLineIndex: event.candidate.sdpMLineIndex,
                    usernameFragment: event.candidate.usernameFragment
                }
            )
                .then(function () {

                    console.log(
                        "✅ Đã gửi ICE Candidate sang Agent"
                    );

                })
                .catch(function (error) {

                    console.error(
                        "❌ Lỗi gửi ICE Candidate:",
                        error
                    );

                });
        };

        // ==========================================
        // 6. CONNECTION STATE
        // ==========================================

        // ======================================================
        // WEBRTC - THEO DÕI TRẠNG THÁI KẾT NỐI
        // ======================================================

        webRtcConnection.onconnectionstatechange =
            function () {

                const state =
                    webRtcConnection.connectionState;

                console.log(
                    "===================================="
                );

                console.log(
                    "🌐 WEBRTC CONNECTION STATE =",
                    state
                );

                console.log(
                    "===================================="
                );

                const status =
                    document.getElementById(
                        "webRtcStatus"
                    );

                if (!status) {
                    return;
                }

                switch (state) {

                    case "new":

                        status.innerText =
                            "📹 WebRTC đang khởi tạo...";

                        break;


                    case "connecting":

                        status.innerText =
                            "🔄 Đang kết nối Camera với Agent...";

                        break;


                    case "connected":

                        status.innerText =
                            "✅ Đã kết nối Camera với Agent.";

                        console.log(
                            "===================================="
                        );

                        console.log(
                            "🎉 WEBRTC CONNECTED"
                        );

                        console.log(
                            "===================================="
                        );

                        break;


                    case "disconnected":

                        status.innerText =
                            "⚠️ WebRTC tạm thời mất kết nối.";

                        break;


                    case "failed":

                        status.innerText =
                            "❌ WebRTC kết nối thất bại.";

                        console.error(
                            "❌ WEBRTC CONNECTION FAILED"
                        );

                        break;


                    case "closed":

                        status.innerText =
                            "📴 Cuộc gọi đã kết thúc.";

                        break;


                    default:

                        status.innerText =
                            "WebRTC: " + state;

                        break;
                }
            };


        // ==========================================
        // 7. TẠO OFFER
        // ==========================================

        const offer =
            await webRtcConnection.createOffer();


        console.log(
            "✅ Offer đã tạo"
        );


        await webRtcConnection.setLocalDescription(
            offer
        );


        console.log(
            "✅ LocalDescription đã thiết lập"
        );


        if (status) {

            status.innerText =
                "📹 Camera/Microphone đang hoạt động — đang chờ Agent...";
        }


        console.log(
            "OFFER =",
            offer
        );


        // ==========================================
        // TẠM THỜI CHƯA GỬI OFFER
        // ==========================================

        // ==========================================
        // GỬI OFFER SANG AGENT QUA SIGNALR
        // ==========================================

        const offerData = {
            type: offer.type,
            sdp: offer.sdp
        };

        console.log("====================================");
        console.log("📤 GỬI WEBRTC OFFER SANG AGENT");
        console.log("DeviceId =", webRtcDeviceId);
        console.log("Offer =", offerData);
        console.log("====================================");

        // =====================================================
        // ĐẢM BẢO SIGNALR ĐÃ CONNECTED TRƯỚC KHI GỬI OFFER
        // =====================================================

        if (activityConnection.state !== signalR.HubConnectionState.Connected) {

            console.log(
                "⏳ SignalR chưa Connected. State =",
                activityConnection.state
            );

            const status =
                document.getElementById("webRtcStatus");

            if (status) {
                status.innerText =
                    "⏳ Đang kết nối SignalR...";
            }

            try {

                await activityConnection.start();

                console.log(
                    "✅ SignalR đã Connected"
                );

            } catch (error) {

                console.error(
                    "❌ Không thể kết nối SignalR:",
                    error
                );

                if (status) {
                    status.innerText =
                        "❌ Không kết nối được SignalR.";
                }

                throw error;
            }
        }

        // =====================================================
        // SAU KHI SIGNALR CONNECTED → GỬI WEBRTC OFFER
        // =====================================================

        console.log(
            "📤 GỬI WEBRTC OFFER",
            webRtcDeviceId
        );

        const offerJson = JSON.stringify(offerData);

        console.log("📤 WEBRTC OFFER JSON =", offerJson);

        await activityConnection.invoke(
            "SendWebRtcOffer",
            webRtcDeviceId,
            offerJson
        );

        console.log(
            "✅ ĐÃ GỬI WEBRTC OFFER",
            webRtcDeviceId
        );

        console.log(
            "✅ ĐÃ GỬI WEBRTC OFFER"
        );

        console.log("✅ Đã gửi WebRTC Offer sang Agent");


    }
    catch (error) {

        console.error(
            "===== WEBRTC START ERROR ====="
        );

        console.error(
            error
        );


        const status =
            document.getElementById(
                "webRtcStatus"
            );


        if (status) {

            status.innerText =
                "❌ Không thể bật Camera/Microphone: " +
                error.message;
        }


        stopWebRtcCall();
    }
}
// ======================================================
// WEBRTC - NÚT GỌI CAMERA
// ======================================================

document.addEventListener("click", function (event) {

    const button = event.target.closest(".btn-camera-call");

    if (!button) {
        return;
    }

    const deviceId = button.getAttribute("data-device-id");

    console.log("====================================");
    console.log("📹 BUTTON GỌI CAMERA");
    console.log("Button =", button);
    console.log("data-device-id =", deviceId);
    console.log("====================================");

    if (!deviceId ||
        deviceId === "${device.deviceId}") {

        console.error(
            "❌ DeviceId không hợp lệ:",
            deviceId
        );

        alert("Không xác định được DeviceId của máy.");

        return;
    }

    startWebRtcCall(deviceId);
});
// ======================================================
// WEBRTC - KẾT THÚC
// ======================================================

const btnEndWebRtc =
    document.getElementById(
        "btnEndWebRtc"
    );


if (btnEndWebRtc) {

    btnEndWebRtc.addEventListener(
        "click",
        function () {

            console.log(
                "📴 Người dùng kết thúc cuộc gọi."
            );


            stopWebRtcCall();

        }
    );
}
function stopWebRtcCall() {

    console.log("===== STOP WEBRTC CALL =====");

    try {

        if (webRtcLocalStream) {

            webRtcLocalStream
                .getTracks()
                .forEach(track => {

                    try {
                        track.stop();
                    }
                    catch (e) {
                        console.warn(
                            "Không thể stop local track:",
                            e
                        );
                    }

                });
        }

        if (webRtcRemoteStream) {

            webRtcRemoteStream
                .getTracks()
                .forEach(track => {

                    try {
                        track.stop();
                    }
                    catch (e) {
                        console.warn(
                            "Không thể stop remote track:",
                            e
                        );
                    }

                });
        }

        if (webRtcConnection) {

            try {
                webRtcConnection.close();
            }
            catch (e) {
                console.warn(
                    "Không thể đóng RTCPeerConnection:",
                    e
                );
            }
        }

    }
    catch (error) {

        console.error(
            "Lỗi stop WebRTC:",
            error
        );
    }

    webRtcConnection = null;
    webRtcLocalStream = null;
    webRtcRemoteStream = null;
    webRtcCallId = null;
    webRtcDeviceId = null;

    const localVideo =
        document.getElementById("webRtcLocalVideo");

    const remoteVideo =
        document.getElementById("webRtcRemoteVideo");

    if (localVideo) {
        localVideo.srcObject = null;
    }

    if (remoteVideo) {
        remoteVideo.srcObject = null;
    }

    const status =
        document.getElementById("webRtcStatus");

    if (status) {
        status.innerText = "Đã kết thúc cuộc gọi.";
    }

    console.log(
        "===== WEBRTC CALL STOPPED ====="
    );
}
// Cho phép thêm web vào Màn hình chính (iPhone cần để nhận thông báo)
document.head.insertAdjacentHTML("beforeend",
    '<link rel="manifest" href="/manifest.json">');
async function sendEmergencyAlarm(deviceId) {
    if (!deviceId) {
        alert("Không tìm thấy mã thiết bị!");
        return;
    }

    const body = prompt("Nhập nội dung báo động khẩn cấp (để trống sẽ gửi mặc định):") 
                 || "Con dừng sử dụng điện thoại ngay lập tức!";

    try {
        const res = await fetch(`${API_BASE_URL}/api/notification/emergency-alarm`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                deviceId: deviceId,
                title: "🚨 BÁO ĐỘNG KHẨN CẤP",
                body: body,
                durationMinutes: 5
            })
        });

        const data = await res.json();
        if (data.success) {
            alert("Đã phát lệnh báo động 5 lần liên tiếp tới thiết bị!");
        } else {
            alert("Lỗi: " + data.error);
        }
    } catch (err) {
        alert("Lỗi kết nối server: " + err.message);
    }
}

