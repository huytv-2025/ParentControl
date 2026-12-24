// ============================================================
// DOCUMENT SCANNER
// CCCD / PASSPORT
// QR + MRZ
// AUTO SCAN
// AUTO SAVE
// ============================================================

(function () {

    "use strict";


    // ========================================================
    // DOM
    // ========================================================

    let modal;
    let video;
    let canvas;

    let btnOpen;
    let btnClose;
    let btnStop;

    let scanStatus;
    let qrStatus;
    let mrzStatus;

    let resultPanel;

    let stream = null;

    let scanning = false;

    let scanTimer = null;

    let ocrBusy = false;

    let documentSaved = false;


    // ========================================================
    // DETECTED DATA
    // ========================================================

    let detectedQRData = "";

    let detectedMRZData = "";

    let currentDocument = null;


    // ========================================================
    // AUTO SAVE TIMER
    // ========================================================

    let autoSaveTimer = null;


    // ========================================================
    // INIT
    // ========================================================

    document.addEventListener("DOMContentLoaded", function () {

        modal =
            document.getElementById("documentScannerModal");

        video =
            document.getElementById("documentCamera");

        canvas =
            document.createElement("canvas");

        btnOpen =
            document.getElementById(
                "btnOpenDocumentScanner"
            );

        btnClose =
            document.getElementById(
                "btnCloseDocumentScanner"
            );

        btnStop =
            document.getElementById(
                "btnStopDocumentScan"
            );

        scanStatus =
            document.getElementById(
                "documentScanStatus"
            );

        qrStatus =
            document.getElementById(
                "documentQRStatus"
            );

        mrzStatus =
            document.getElementById(
                "documentMRZStatus"
            );

        resultPanel =
            document.getElementById(
                "documentScanResult"
            );


        if (!btnOpen) {

            console.warn(
                "btnOpenDocumentScanner không tồn tại."
            );

            return;
        }


        btnOpen.addEventListener(
            "click",
            openScanner
        );


        if (btnClose) {

            btnClose.addEventListener(
                "click",
                closeScanner
            );

        }


        if (btnStop) {

            btnStop.addEventListener(
                "click",
                closeScanner
            );

        }


        console.log(
            "DOCUMENT SCANNER READY"
        );

    });


    // ========================================================
    // OPEN
    // ========================================================

    async function openScanner() {

        documentSaved = false;

        detectedQRData = "";

        detectedMRZData = "";

        currentDocument = null;

        resultPanel.style.display = "none";


        setQRStatus(
            "🔍 QR: Đang tìm..."
        );

        setMRZStatus(
            "🔍 MRZ: Đang tìm..."
        );

        setScanStatus(
            "📷 Đang mở camera..."
        );


        modal.style.display = "block";


        try {

            await startCamera();

        }
        catch (error) {

            console.error(
                "Camera error:",
                error
            );

            setScanStatus(
                "❌ Không mở được camera: " +
                error.message
            );

        }

    }


    // ========================================================
    // CAMERA
    // ========================================================

    async function startCamera() {

        if (!navigator.mediaDevices ||
            !navigator.mediaDevices.getUserMedia) {

            throw new Error(
                "Trình duyệt không hỗ trợ Camera."
            );

        }


        stopCamera();


        stream =
            await navigator.mediaDevices.getUserMedia({

                video: {

                    facingMode: {
                        ideal: "environment"
                    },

                    width: {
                        ideal: 1920
                    },

                    height: {
                        ideal: 1080
                    }

                },

                audio: false

            });


        video.srcObject = stream;


        await video.play();


        scanning = true;


        setScanStatus(
            "🟢 Camera đang hoạt động - đưa QR/MRZ vào khung."
        );


        scanLoop();

    }


    // ========================================================
    // SCAN LOOP
    // ========================================================

    function scanLoop() {

        if (!scanning)
            return;


        if (!video.videoWidth ||
            !video.videoHeight) {

            scanTimer =
                setTimeout(
                    scanLoop,
                    500
                );

            return;

        }


        scanQR();


        // OCR không chạy liên tục quá nhanh.
        if (!ocrBusy) {

            scanMRZ();

        }


        scanTimer =
            setTimeout(
                scanLoop,
                1200
            );

    }


    // ========================================================
    // QR
    // ========================================================

    function scanQR() {

        if (typeof jsQR === "undefined") {

            console.warn(
                "jsQR chưa được load."
            );

            return;

        }


        const width =
            video.videoWidth;

        const height =
            video.videoHeight;


        canvas.width = width;
        canvas.height = height;


        const ctx =
            canvas.getContext("2d", {
                willReadFrequently: true
            });


        ctx.drawImage(
            video,
            0,
            0,
            width,
            height
        );


        const imageData =
            ctx.getImageData(
                0,
                0,
                width,
                height
            );


        const code =
            jsQR(
                imageData.data,
                width,
                height,
                {
                    inversionAttempts:
                        "attemptBoth"
                }
            );


        if (!code)
            return;


        const qrText =
            (code.data || "").trim();


        if (!qrText)
            return;


        console.log(
            "QR DETECTED:",
            qrText
        );


        if (qrText !== detectedQRData) {

            detectedQRData = qrText;

            setQRStatus(
                "✅ QR: Đã nhận"
            );


            processDetectedData();

        }

    }


    // ========================================================
    // MRZ OCR
    // ========================================================

    async function scanMRZ() {

        if (typeof Tesseract === "undefined") {

            console.warn(
                "Tesseract chưa được load."
            );

            return;

        }


        ocrBusy = true;


        try {

            const width =
                video.videoWidth;

            const height =
                video.videoHeight;


            /*
             * MRZ thường nằm phía dưới giấy tờ.
             *
             * Không OCR toàn bộ ảnh.
             *
             * Chỉ lấy khoảng 45% phía dưới.
             */

            const cropTop =
                Math.floor(
                    height * 0.50
                );

            const cropHeight =
                Math.floor(
                    height * 0.45
                );


            canvas.width = width;
            canvas.height = cropHeight;


            const ctx =
                canvas.getContext("2d", {
                    willReadFrequently: true
                });


            ctx.drawImage(
                video,

                0,
                cropTop,
                width,
                cropHeight,

                0,
                0,
                width,
                cropHeight
            );


            /*
             * Phóng to ảnh OCR.
             */

            const scale = 1.5;

            const ocrCanvas =
                document.createElement("canvas");

            ocrCanvas.width =
                width * scale;

            ocrCanvas.height =
                cropHeight * scale;


            const ocrCtx =
                ocrCanvas.getContext("2d", {
                    willReadFrequently: true
                });


            ocrCtx.drawImage(
                canvas,
                0,
                0,
                ocrCanvas.width,
                ocrCanvas.height
            );


            const result =
                await Tesseract.recognize(
                    ocrCanvas,
                    "eng",
                    {
                        logger: function (m) {

                            if (m.status === "recognizing text") {

                                const percent =
                                    Math.round(
                                        (m.progress || 0) * 100
                                    );

                                setMRZStatus(
                                    "🔍 MRZ: OCR " +
                                    percent +
                                    "%"
                                );

                            }

                        }
                    }
                );


            const text =
                result?.data?.text || "";


            const normalized =
                normalizeOCRText(text);


            console.log(
                "OCR:",
                text
            );


            console.log(
                "OCR NORMALIZED:",
                normalized
            );


            if (!normalized)
                return;


            const mrz =
                detectMRZ(normalized);


            if (!mrz)
                return;


            if (mrz !== detectedMRZData) {

                detectedMRZData = mrz;


                setMRZStatus(
                    "✅ MRZ: Đã nhận"
                );


                processDetectedData();

            }

        }
        catch (error) {

            console.error(
                "MRZ OCR error:",
                error
            );

        }
        finally {

            ocrBusy = false;

        }

    }


    // ========================================================
    // NORMALIZE OCR
    // ========================================================

    function normalizeOCRText(text) {

        return text

            .toUpperCase()

            .replace(/\r/g, "\n")

            .replace(/[|]/g, "<")

            .replace(/[«]/g, "<")

            .replace(/[ ]{2,}/g, " ")

            .split("\n")

            .map(x => x.trim())

            .filter(x => x.length > 5)

            .join("\n");

    }


    // ========================================================
    // DETECT MRZ
    // ========================================================

    function detectMRZ(text) {

        const lines =
            text
                .split("\n")
                .map(x =>
                    x
                        .replace(/ /g, "")
                        .trim()
                )
                .filter(x => x.length >= 15);


        /*
         * Passport TD3:
         *
         * P<...
         * ..............
         */

        for (let i = 0; i < lines.length - 1; i++) {

            const a = lines[i];

            const b = lines[i + 1];


            if (
                /^P[A-Z<]/.test(a) &&
                a.length >= 30 &&
                b.length >= 30
            ) {

                return (
                    a +
                    "\n" +
                    b
                );

            }

        }


        /*
         * CCCD / ID dạng ID...
         *
         * Không ép buộc phải đúng 100%.
         */

        for (let i = 0; i < lines.length - 2; i++) {

            const a = lines[i];

            const b = lines[i + 1];

            const c = lines[i + 2];


            if (
                /^ID[A-Z0-9<]/.test(a) &&
                b.length >= 20 &&
                c.length >= 10
            ) {

                return (
                    a +
                    "\n" +
                    b +
                    "\n" +
                    c
                );

            }

        }


        return null;

    }


    // ========================================================
    // PROCESS
    // ========================================================

    function processDetectedData() {

        if (documentSaved)
            return;


        let qrObject = null;

        let mrzObject = null;


        if (detectedQRData) {

            qrObject =
                parseQR(
                    detectedQRData
                );

        }


        if (detectedMRZData) {

            mrzObject =
                parseMRZ(
                    detectedMRZData
                );

        }


        currentDocument =
            mergeDocumentData(
                qrObject,
                mrzObject
            );


        showDocumentResult(
            currentDocument
        );


        /*
         * Không lưu ngay.
         *
         * Cho QR và MRZ thêm thời gian
         * xuất hiện.
         */

        scheduleAutoSave();

    }


    // ========================================================
    // QR PARSER
    // ========================================================

    function parseQR(data) {

        /*
         * QUAN TRỌNG:
         *
         * Chưa biết chính xác format QR
         * của loại CCCD mà bạn đang sử dụng.
         *
         * Vì vậy không được tự ý coi
         * vị trí ký tự là field.
         */

        const result = {

            documentType:
                "CCCD",

            documentNumber:
                null,

            fullName:
                null,

            dateOfBirth:
                null,

            gender:
                null,

            nationality:
                null,

            address:
                null,

            issueDate:
                null,

            expiryDate:
                null,

            qrData:
                data

        };


        /*
         * Nếu QR là JSON
         */

        try {

            const json =
                JSON.parse(data);


            if (json) {

                result.documentNumber =
                    json.documentNumber ||
                    json.id ||
                    json.cccd ||
                    json.soCCCD ||
                    null;


                result.fullName =
                    json.fullName ||
                    json.name ||
                    json.hoTen ||
                    null;


                result.dateOfBirth =
                    json.dateOfBirth ||
                    json.birthDate ||
                    json.ngaySinh ||
                    null;


                result.gender =
                    json.gender ||
                    json.gioiTinh ||
                    null;


                result.nationality =
                    json.nationality ||
                    json.quocTich ||
                    null;


                result.address =
                    json.address ||
                    json.diaChi ||
                    null;


                result.issueDate =
                    json.issueDate ||
                    json.ngayCap ||
                    null;


                result.expiryDate =
                    json.expiryDate ||
                    json.expireDate ||
                    json.ngayHetHan ||
                    null;

            }

        }
        catch {

            /*
             * QR không phải JSON.
             *
             * Giữ nguyên QR RAW.
             */

        }


        return result;

    }


    // ========================================================
    // MRZ PARSER
    // ========================================================

    function parseMRZ(mrz) {

        const lines =
            mrz
                .split("\n")
                .map(x =>
                    x.trim()
                );


        const result = {

            documentType:
                "CCCD / ID",

            documentNumber:
                null,

            fullName:
                null,

            dateOfBirth:
                null,

            gender:
                null,

            nationality:
                null,

            address:
                null,

            issueDate:
                null,

            expiryDate:
                null,

            mrz:
                mrz

        };


        /*
         * PASSPORT
         */

        if (
            lines.length >= 2 &&
            /^P[A-Z<]/.test(lines[0])
        ) {

            const line1 =
                lines[0];

            const line2 =
                lines[1];


            result.documentType =
                "Passport";


            /*
             * Passport TD3
             *
             * P<UTOERIKSSON<<ANNA<MARIA...
             */

            const namePart =
                line1.substring(5);


            const namePieces =
                namePart
                    .split("<<");


            if (namePieces.length >= 1) {

                result.fullName =
                    namePieces
                        .join(" ")
                        .replace(/</g, " ")
                        .replace(/\s+/g, " ")
                        .trim();

            }


            /*
             * Document number
             */

            if (line2.length >= 9) {

                result.documentNumber =
                    line2
                        .substring(0, 9)
                        .replace(/</g, "")
                        .trim();

            }


            /*
             * Nationality
             */

            if (line2.length >= 13) {

                result.nationality =
                    line2.substring(
                        10,
                        13
                    );

            }


            /*
             * Date of birth
             *
             * YYMMDD
             */

            if (line2.length >= 20) {

                const dob =
                    line2.substring(
                        13,
                        19
                    );


                result.dateOfBirth =
                    convertMRZDate(
                        dob
                    );

            }


            /*
             * Gender
             */

            if (line2.length >= 21) {

                const gender =
                    line2.substring(
                        20,
                        21
                    );


                if (
                    gender === "M" ||
                    gender === "F"
                ) {

                    result.gender =
                        gender === "M"
                            ? "Nam"
                            : "Nữ";

                }

            }


            /*
             * Expiry
             */

            if (line2.length >= 28) {

                const expiry =
                    line2.substring(
                        21,
                        27
                    );


                result.expiryDate =
                    convertMRZDate(
                        expiry,
                        true
                    );

            }


            return result;

        }


        /*
         * IDV...
         *
         * Chỉ lấy những thông tin
         * có mức độ tin cậy đủ cao.
         */

        if (
            lines.length >= 3 &&
            /^ID/.test(lines[0])
        ) {

            result.documentType =
                "CCCD / ID";


            /*
             * HỌ TÊN:
             *
             * thường nằm ở dòng cuối.
             */

            const nameLine =
                lines[2];


            if (
                nameLine &&
                nameLine.includes("<")
            ) {

                result.fullName =
                    nameLine
                        .replace(/</g, " ")
                        .replace(/\s+/g, " ")
                        .trim();

            }


            /*
             * Quốc tịch
             *
             * VNM nếu có.
             */

            const nationalityMatch =
                lines[1].match(
                    /VNM/
                );


            if (nationalityMatch) {

                result.nationality =
                    "VNM";

            }


            /*
             * Giới tính
             */

            const genderMatch =
                lines[1].match(
                    /[MF]/
                );


            if (genderMatch) {

                result.gender =
                    genderMatch[0] === "M"
                        ? "Nam"
                        : "Nữ";

            }


            /*
             * KHÔNG tự đoán:
             *
             * documentNumber
             * issueDate
             * expiryDate
             * address
             *
             * từ chuỗi IDV...
             *
             * nếu chưa xác định chính xác
             * chuẩn dữ liệu.
             */


            return result;

        }


        return result;

    }


    // ========================================================
    // MERGE
    // ========================================================

    function mergeDocumentData(
        qr,
        mrz
    ) {

        const result = {

            documentType:
                null,

            documentNumber:
                null,

            fullName:
                null,

            dateOfBirth:
                null,

            gender:
                null,

            nationality:
                null,

            address:
                null,

            issueDate:
                null,

            expiryDate:
                null,

            mrz:
                detectedMRZData || null,

            qrData:
                detectedQRData || null

        };


        /*
         * QR được ưu tiên
         * nếu QR có dữ liệu.
         */

        if (qr) {

            Object.keys(result)
                .forEach(key => {

                    if (
                        qr[key] !== null &&
                        qr[key] !== undefined &&
                        qr[key] !== ""
                    ) {

                        result[key] =
                            qr[key];

                    }

                });

        }


        /*
         * MRZ chỉ bổ sung
         * field còn thiếu.
         */

        if (mrz) {

            Object.keys(result)
                .forEach(key => {

                    if (
                        (
                            result[key] === null ||
                            result[key] === ""
                        ) &&
                        mrz[key] !== null &&
                        mrz[key] !== undefined &&
                        mrz[key] !== ""
                    ) {

                        result[key] =
                            mrz[key];

                    }

                });

        }


        return result;

    }


    // ========================================================
    // SHOW RESULT
    // ========================================================

    function showDocumentResult(data) {

        if (!data)
            return;


        resultPanel.style.display =
            "block";


        setValue(
            "txtDocumentType",
            data.documentType
        );


        setValue(
            "txtDocumentNumber",
            data.documentNumber
        );


        setValue(
            "txtFullName",
            data.fullName
        );


        setValue(
            "txtDateOfBirth",
            normalizeDateInput(
                data.dateOfBirth
            )
        );


        setValue(
            "txtGender",
            data.gender
        );


        setValue(
            "txtNationality",
            data.nationality
        );


        setValue(
            "txtAddress",
            data.address
        );


        setValue(
            "txtIssueDate",
            normalizeDateInput(
                data.issueDate
            )
        );


        setValue(
            "txtExpiryDate",
            normalizeDateInput(
                data.expiryDate
            )
        );


        setValue(
            "txtMRZ",
            data.mrz
        );


        setValue(
            "txtQRData",
            data.qrData
        );

    }


    // ========================================================
    // AUTO SAVE
    // ========================================================

    function scheduleAutoSave() {

        if (documentSaved)
            return;


        clearTimeout(
            autoSaveTimer
        );


        /*
         * Chờ 1.5 giây.
         *
         * Nếu QR vừa nhận được
         * rồi MRZ xuất hiện,
         * timer sẽ reset.
         */

        autoSaveTimer =
            setTimeout(
                autoSaveDocument,
                1500
            );

    }


    // ========================================================
    // AUTO SAVE
    // ========================================================

    async function autoSaveDocument() {

        if (documentSaved)
            return;


        if (!currentDocument)
            return;


        /*
         * Phải có ít nhất QR hoặc MRZ.
         */

        if (
            !currentDocument.qrData &&
            !currentDocument.mrz
        ) {

            return;

        }


        setScanStatus(
            "💾 Đang kiểm tra và lưu dữ liệu..."
        );


        try {

            const response =
                await fetch(
                    "/api/document/save",
                    {
                        method: "POST",

                        headers: {
                            "Content-Type":
                                "application/json"
                        },

                        body:
                            JSON.stringify(
                                currentDocument
                            )

                    }
                );


            const data =
                await response.json();


            if (!response.ok) {

                throw new Error(
                    data.message ||
                    "Không lưu được dữ liệu."
                );

            }


            documentSaved = true;


            setScanStatus(
                "✅ Đã lưu tự động vào SQL. ID = " +
                data.id
            );


            setDocumentSaveStatus(
                "✅ Đã lưu tự động thành công."
            );


            /*
             * Cho người dùng nhìn thấy
             * kết quả khoảng 2 giây.
             */

            setTimeout(
                closeScanner,
                2500
            );

        }
        catch (error) {

            console.error(
                "AUTO SAVE ERROR:",
                error
            );


            setScanStatus(
                "❌ Lưu thất bại: " +
                error.message
            );


            setDocumentSaveStatus(
                "❌ " +
                error.message
            );

        }

    }


    // ========================================================
    // CLOSE
    // ========================================================

    function closeScanner() {

        scanning = false;


        clearTimeout(
            scanTimer
        );


        clearTimeout(
            autoSaveTimer
        );


        stopCamera();


        if (modal) {

            modal.style.display =
                "none";

        }

    }


    // ========================================================
    // STOP CAMERA
    // ========================================================

    function stopCamera() {

        if (stream) {

            stream
                .getTracks()
                .forEach(track => {

                    track.stop();

                });

            stream = null;

        }


        if (video) {

            video.srcObject =
                null;

        }

    }


    // ========================================================
    // HELPERS
    // ========================================================

    function setScanStatus(text) {

        if (scanStatus) {

            scanStatus.textContent =
                text;

        }

    }


    function setQRStatus(text) {

        if (qrStatus) {

            qrStatus.textContent =
                text;

        }

    }


    function setMRZStatus(text) {

        if (mrzStatus) {

            mrzStatus.textContent =
                text;

        }

    }


    function setDocumentSaveStatus(text) {

        const el =
            document.getElementById(
                "documentSaveStatus"
            );

        if (el) {

            el.textContent =
                text;

        }

    }


    function setValue(id, value) {

        const el =
            document.getElementById(id);


        if (!el)
            return;


        el.value =
            value === null ||
                value === undefined
                ? ""
                : value;

    }


    function normalizeDateInput(value) {

        if (!value)
            return "";


        /*
         * Nếu đã là yyyy-MM-dd
         */

        if (
            /^\d{4}-\d{2}-\d{2}$/.test(value)
        ) {

            return value;

        }


        /*
         * dd/MM/yyyy
         */

        let m =
            value.match(
                /^(\d{2})\/(\d{2})\/(\d{4})$/
            );


        if (m) {

            return (
                m[3] +
                "-" +
                m[2] +
                "-" +
                m[1]
            );

        }


        return value;

    }


    function convertMRZDate(
        value,
        expiry = false
    ) {

        if (!/^\d{6}$/.test(value))
            return null;


        const yy =
            parseInt(
                value.substring(0, 2)
            );


        const mm =
            value.substring(2, 4);

        const dd =
            value.substring(4, 6);


        let year;


        if (expiry) {

            /*
             * Passport expiry:
             * thường nằm trong tương lai.
             */

            year =
                yy >= 50
                    ? 1900 + yy
                    : 2000 + yy;

        }
        else {

            /*
             * DOB.
             */

            year =
                yy >= 30
                    ? 1900 + yy
                    : 2000 + yy;

        }


        return (
            year +
            "-" +
            mm +
            "-" +
            dd
        );

    }
    function animateScanLine() {
        const line = document.getElementById("documentScanLine");

        if (!line) {
            return;
        }

        let down = true;

        setInterval(() => {
            if (!documentScannerRunning) {
                return;
            }

            line.style.top = down ? "90%" : "5%";
            down = !down;
        }, 1000);
    }
})();