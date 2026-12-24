// ============================================================
// ASSET QR - LIQUIDATION - TSCĐ (đầy đủ + sạch)
// ============================================================
(function () {
    "use strict";

    const API_BASE = "/api/liquidation";
    const SCAN_HUB = "/liquidationScanHub";

    // Elements
    let assetFilter = null;
    let liquidationDepartment = null;
    let liquidationPeriod = null;
    let liquidationSearch = null;
    let btnLiquidationSearch = null;
    let btnLiquidationScan = null;
    let liquidationTableBody = null;
    let liquidationTotal = null;
    let liquidationScanned = null;
    let liquidationRemaining = null;

    // State
    let currentPeriod = "";
    let currentDepartment = "";
    let currentSearch = "";
    let currentAssets = [];
    let scanSessionId = null;
    let scanConnection = null;
    let scanStarted = false;

    function init() {
        assetFilter = document.getElementById("assetLiquidationFilter");
        liquidationDepartment = document.getElementById("liquidationDepartment");
        liquidationPeriod = document.getElementById("liquidationPeriod");
        liquidationSearch = document.getElementById("liquidationSearch");
        btnLiquidationSearch = document.getElementById("btnLiquidationSearch");
        btnLiquidationScan = document.getElementById("btnLiquidationScan");
        liquidationTableBody = document.getElementById("assetLiquidationTableBody");
        liquidationTotal = document.getElementById("liquidationTotal");
        liquidationScanned = document.getElementById("liquidationScanned");
        liquidationRemaining = document.getElementById("liquidationRemaining");

        bindEvents();
        console.log("=== ASSET LIQUIDATION MODULE READY ===");
    }

    function bindEvents() {
        if (liquidationDepartment) {
            liquidationDepartment.addEventListener("change", function () {
                currentDepartment = this.value || "";
                loadAssets();
            });
        }

        if (liquidationSearch) {
            liquidationSearch.addEventListener("keydown", function (e) {
                if (e.key === "Enter") {
                    e.preventDefault();
                    currentSearch = this.value.trim();
                    loadAssets();
                }
            });
        }

        if (btnLiquidationSearch) {
            btnLiquidationSearch.addEventListener("click", function () {
                currentSearch = liquidationSearch ? liquidationSearch.value.trim() : "";
                loadAssets();
            });
        }

        if (liquidationPeriod) {
            liquidationPeriod.addEventListener("input", function () {
                this.value = this.value.replace(/\D/g, "").substring(0, 6);
            });
            liquidationPeriod.addEventListener("change", function () {
                const period = this.value.trim();
                if (isValidPeriod(period)) {
                    currentPeriod = period;
                    loadAssets();
                }
            });
            liquidationPeriod.addEventListener("keydown", function (e) {
                if (e.key === "Enter") {
                    e.preventDefault();
                    const period = this.value.trim();
                    if (!isValidPeriod(period)) {
                        alert("Kỳ kiểm kê phải có dạng YYYYMM.");
                        return;
                    }
                    currentPeriod = period;
                    loadAssets();
                }
            });
        }

        if (btnLiquidationScan) {
            btnLiquidationScan.addEventListener("click", startPhoneScan);
        }
    }
    const btnCancel = document.getElementById("btnCancelLiquidationScan");
    if (btnCancel) {
        btnCancel.addEventListener("click", function () {
            stopPhoneScan();
            const panel = document.getElementById("liquidationScanPanel");
            if (panel) panel.style.display = "none";
            if (btnLiquidationScan) {
                btnLiquidationScan.textContent = "📷 Quét QR";
                btnLiquidationScan.disabled = false;
            }
        });
    }
    // ========== PUBLIC ==========
    window.showAssetLiquidation = function () {
        console.log("=== SHOW TSCĐ ===");
        const inv = document.getElementById("inventoryLiquidationSection");
        if (assetFilter) assetFilter.style.display = "block";
        if (inv) inv.style.display = "none";
        loadDepartments();
    };

    window.hideAssetLiquidation = function () {
        if (assetFilter) assetFilter.style.display = "none";
        stopPhoneScan();
    };

    function getDatabase() {
        if (typeof getCurrentDatabase === "function") {
            const db = getCurrentDatabase();
            if (db) return db;
        }
        return localStorage.getItem("parentControlAssetQrCurrentDatabase") || "";
    }

    function isValidPeriod(period) {
        return /^\d{6}$/.test(period || "");
    }

    // ========== LOAD DEPARTMENTS ==========
    async function loadDepartments() {
        const database = getDatabase();
        if (!database || !liquidationDepartment) return;

        try {
            const url = API_BASE + "/departments?database=" + encodeURIComponent(database);
            console.log("Load liquidation departments:", url);

            const response = await fetch(url);
            const data = await response.json();

            if (!response.ok || !data.success) {
                throw new Error(data.message || "Lỗi tải bộ phận");
            }

            // API trả về "items", không phải "departments"
            const list = data.items || data.departments || [];

            liquidationDepartment.innerHTML = `<option value="">-- Tất cả bộ phận --</option>`;

            list.forEach(function (d) {
                const opt = document.createElement("option");
                if (typeof d === "string") {
                    opt.value = d;
                    opt.textContent = d;
                } else {
                    opt.value = d.departmentCode || d.DepartmentCode || d.code || "";
                    opt.textContent = (d.departmentName || d.DepartmentName || opt.value) +
                        (d.assetCount ? ` (${d.assetCount})` : "");
                }
                if (opt.value) {
                    liquidationDepartment.appendChild(opt);
                }
            });

        } catch (err) {
            console.error("Load departments error:", err);
        }
    }

    // ========== LOAD ASSETS ==========
    async function loadAssets() {
        const database = getDatabase();
        const period = liquidationPeriod ? liquidationPeriod.value.trim() : currentPeriod;
        const department = liquidationDepartment ? liquidationDepartment.value : "";
        const search = liquidationSearch ? liquidationSearch.value.trim() : "";

        if (!database) return;
        if (!isValidPeriod(period)) {
            clearTable();
            return;
        }

        currentPeriod = period;
        currentDepartment = department;
        currentSearch = search;

        const url = API_BASE + "/assets"
            + "?database=" + encodeURIComponent(database)
            + "&departmentCode=" + encodeURIComponent(department)
            + "&period=" + encodeURIComponent(period)
            + "&search=" + encodeURIComponent(search)
            + "&page=1&pageSize=200";

        console.log("Load liquidation assets:", url);

        try {
            const response = await fetch(url);
            const data = await response.json();
            if (!response.ok || !data.success) throw new Error(data.message || "Lỗi tải TSCĐ");

            currentAssets = data.items || data.assets || [];
            renderAssets(currentAssets);
            updateStatistics(data);
        } catch (err) {
            console.error(err);
            clearTable();
            alert("Không tải được danh sách TSCĐ.\n\n" + err.message);
        }
    }

    // ========== RENDER ==========
    function renderAssets(items) {
        if (!liquidationTableBody) return;
        liquidationTableBody.innerHTML = "";

        if (!items || !items.length) {
            liquidationTableBody.innerHTML = `<tr><td colspan="10" style="text-align:center;padding:30px;color:#6b7280;">Không có TSCĐ phù hợp.</td></tr>`;
            updateStatistics({ total: 0, scanned: 0, remaining: 0 });
            return;
        }

        items.forEach(function (item, index) {
            const code = item.assetItemCode || item.AssetItemCode || item.code || "";
            const name = item.remarkedName || item.RemarkedName || item.assetName || "";
            const serial = item.serialNumber || item.SerialNumber || "";
            const department = item.departmentCode || item.DepartmentCode || "";
            const location = item.locationCode || item.LocationCode || "";
            const bookQty = Number(item.quantity || item.Quantity || 1);
            const slvQty = Number(item.slvQty || item.SLVQty || 0);
            const scanned = slvQty > 0;

            const qrText = (item.qrText || item.QrText || item.qrCode || item.QrCode || "").toString().trim();
            const hasQr = qrText !== "";

            const tr = document.createElement("tr");
            tr.dataset.code = code;
            const qrId = "liq-qr-" + index;

            tr.innerHTML = `
            <td style="text-align:center;">${index + 1}</td>
            <td><strong>${escapeHtml(code)}</strong></td>
            <td>${escapeHtml(name)}</td>
            <td>${escapeHtml(serial)}</td>
            <td>${escapeHtml(department)}</td>
            <td>${escapeHtml(location)}</td>
            <td style="text-align:right;">${formatNumber(bookQty)}</td>
            <td style="text-align:center;">
                <input type="number" step="any" min="0" class="form-control asset-slv"
                       value="${slvQty}" data-code="${escapeHtml(code)}" style="width:90px;" />
            </td>
            <td style="text-align:center; vertical-align:middle; padding:6px;">
                <div id="${qrId}"
                     style="display:inline-block; width:70px; height:70px; background:#fff; border:1px solid #e5e7eb; border-radius:6px; overflow:hidden;">
                </div>
            </td>
            <td style="text-align:center;">
                <span class="asset-status ${scanned ? "status-ok" : "status-pending"}">
                    ${scanned ? "Đã kiểm kê" : "Chưa kiểm kê"}
                </span>
            </td>
        `;

            liquidationTableBody.appendChild(tr);

            // Vẽ QR sau khi DOM đã gắn
            if (hasQr && typeof QRCode !== "undefined") {
                setTimeout(function () {
                    const qrEl = document.getElementById(qrId);
                    if (!qrEl) return;

                    try {
                        qrEl.innerHTML = "";
                        new QRCode(qrEl, {
                            text: qrText,
                            width: 64,
                            height: 64,
                            colorDark: "#000000",
                            colorLight: "#ffffff",
                            correctLevel: QRCode.CorrectLevel ? QRCode.CorrectLevel.M : 0
                        });
                    } catch (e) {
                        console.warn("QR draw fail:", code, qrText, e);
                        qrEl.innerHTML = `<span style="font-size:10px;color:#6b7280;word-break:break-all;">${escapeHtml(qrText)}</span>`;
                    }
                }, 30);
            } else {
                const qrEl = document.getElementById(qrId);
                if (qrEl) {
                    qrEl.innerHTML = `<span style="color:#9ca3af;line-height:70px;">—</span>`;
                }
            }

            const input = tr.querySelector(".asset-slv");
            if (input) {
                input.addEventListener("change", function () {
                    const counted = Number(this.value || 0);
                    const statusEl = tr.querySelector(".asset-status");
                    if (statusEl) {
                        statusEl.textContent = counted === 0 ? "Chưa kiểm kê" : "Đã kiểm kê";
                        statusEl.className = "asset-status " + (counted === 0 ? "status-pending" : "status-ok");
                    }
                });
            }
        });
    }
    function updateStatistics(data) {
        const total = Number(data.total || data.totalCount || data.count || currentAssets.length || 0);
        const scanned = Number(data.scanned || data.scannedCount || 0);
        const remaining = Number(data.remaining || data.remainingCount || Math.max(total - scanned, 0));

        if (liquidationTotal) liquidationTotal.textContent = formatNumber(total);
        if (liquidationScanned) liquidationScanned.textContent = formatNumber(scanned);
        if (liquidationRemaining) liquidationRemaining.textContent = formatNumber(remaining);
    }

    function clearTable() {
        currentAssets = [];
        if (liquidationTableBody) {
            liquidationTableBody.innerHTML = `<tr><td colspan="9" style="text-align:center;padding:30px;color:#6b7280;">Nhập Kỳ kiểm kê để tải dữ liệu.</td></tr>`;
        }
        updateStatistics({ total: 0, scanned: 0, remaining: 0 });
    }

    // ========================================================
    // SCAN CAMERA (giữ nguyên chức năng cũ)
    // ========================================================
    async function startPhoneScan() {
        const database = getDatabase();
        const period = liquidationPeriod ? liquidationPeriod.value.trim() : currentPeriod;

        if (!database) {
            alert("Bạn chưa chọn Data SMILE.");
            return;
        }
        if (!isValidPeriod(period)) {
            alert("Kỳ kiểm kê phải có dạng YYYYMM.");
            return;
        }

        scanSessionId = generateSessionId();

        // URL mà điện thoại sẽ mở
        const scanUrl = window.location.origin + "/liquidation-scan.html?sessionId=" + encodeURIComponent(scanSessionId);
        // Nếu bạn dùng trang AssetQr/Scan thì đổi thành:
        // const scanUrl = window.location.origin + "/AssetQr/Scan?sessionId=" + encodeURIComponent(scanSessionId);

        console.log("Liquidation Scan SessionId:", scanSessionId);
        console.log("Scan URL:", scanUrl);

        try {
            await connectScanHub();
            scanStarted = true;

            // Hiện panel QR
            const panel = document.getElementById("liquidationScanPanel");
            const qrContainer = document.getElementById("liquidationScanQr");
            const urlEl = document.getElementById("liquidationScanUrl");
            const statusEl = document.getElementById("liquidationScanStatus");

            if (panel) panel.style.display = "block";
            if (urlEl) urlEl.textContent = "Mở trên điện thoại: " + scanUrl;
            if (statusEl) {
                statusEl.className = "status info";
                statusEl.textContent = "Dùng điện thoại quét mã QR bên dưới.";
            }

            // Vẽ QR
            if (qrContainer && typeof QRCode !== "undefined") {
                qrContainer.innerHTML = "";
                new QRCode(qrContainer, {
                    text: scanUrl,
                    width: 220,
                    height: 220
                });
            }

            if (btnLiquidationScan) {
                btnLiquidationScan.textContent = "Đang chờ quét...";
                btnLiquidationScan.disabled = true;
            }

        } catch (error) {
            console.error("Start liquidation scan error:", error);
            alert("Không kết nối được máy quét.\n\n" + error.message);
        }
    }

    async function connectScanHub() {
        if (typeof signalR === "undefined") {
            throw new Error("Chưa tải thư viện SignalR.");
        }

        // Đã kết nối rồi → chỉ join lại session
        if (scanConnection && scanConnection.state === signalR.HubConnectionState.Connected) {
            await scanConnection.invoke("JoinAsDesktop", scanSessionId);
            return;
        }

        scanConnection = new signalR.HubConnectionBuilder()
            .withUrl(SCAN_HUB)
            .withAutomaticReconnect()
            .build();

        // Đúng event theo Hub của bạn
        scanConnection.on("ScanReceived", function (data) {
            console.log("ScanReceived:", data);
            const text = data?.text || data?.Text || "";
            handleScanResult(text);
        });

        scanConnection.on("PhoneConnected", function (data) {
            console.log("Phone đã kết nối:", data);
            if (btnLiquidationScan) {
                btnLiquidationScan.textContent = "📱 Điện thoại đã kết nối - đang chờ quét...";
            }
        });

        await scanConnection.start();
        await scanConnection.invoke("JoinAsDesktop", scanSessionId);

        console.log("Liquidation Scan Hub connected. Session:", scanSessionId);
    }

    async function handleScanResult(raw) {
        console.log("Liquidation QR result:", raw);
        if (!raw) return;

        const code = String(raw).trim();
        if (!code) return;

        // Tìm dòng trong bảng
        const row = findAssetRow(code);
        if (row) {
            const input = row.querySelector(".asset-slv");
            if (input) {
                const oldValue = Number(input.value || 0);
                input.value = oldValue + 1;
                input.dispatchEvent(new Event("change", { bubbles: true }));
            }
        }

        // Lưu lên server
        await saveScan(code);
    }
    function findAssetRow(code) {
        if (!liquidationTableBody) return null;
        const rows = liquidationTableBody.querySelectorAll("tr[data-code]");
        for (const row of rows) {
            if (String(row.dataset.code).trim() === String(code).trim()) {
                return row;
            }
        }
        return null;
    }

    async function saveScan(code) {
        const database = getDatabase();
        const period = liquidationPeriod ? liquidationPeriod.value.trim() : currentPeriod;
        const department = liquidationDepartment ? liquidationDepartment.value : "";

        if (!database || !isValidPeriod(period) || !code) return;

        try {
            const response = await fetch(API_BASE + "/scan", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    database: database,
                    period: period,
                    departmentCode: department,
                    assetItemCode: code,
                    objectType: "asset"
                })
            });

            const data = await response.json();
            console.log("Liquidation scan save:", data);

            if (!response.ok || !data.success) {
                throw new Error(data.message || "Không lưu được kết quả quét.");
            }

            // Reload để lấy số liệu mới nhất
            await loadAssets();
        } catch (error) {
            console.error("Save liquidation scan error:", error);
        }
    }

    async function stopPhoneScan() {
        scanStarted = false;

        if (btnLiquidationScan) {
            btnLiquidationScan.textContent = "📷 Quét QR";
            btnLiquidationScan.disabled = false;
        }

        if (scanConnection) {
            try {
                await scanConnection.stop();
            } catch (e) {
                console.warn(e);
            }
            scanConnection = null;
        }

        scanSessionId = null;
    }
    function generateSessionId() {
        if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function") {
            return crypto.randomUUID();
        }
        return Date.now().toString(36) + "-" + Math.random().toString(36).substring(2, 12);
    }

    // ========== HELPERS ==========
    function formatNumber(v) {
        return Number(v || 0).toLocaleString("vi-VN", {
            minimumFractionDigits: 0,
            maximumFractionDigits: 4
        });
    }

    function escapeHtml(v) {
        return String(v ?? "")
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#039;");
    }

    // Init
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
})();