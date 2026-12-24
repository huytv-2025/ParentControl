// ============================================================
// INVENTORY LIQUIDATION - HÀNG HÓA
// Khớp HTML: inventoryTableBody, btnInventoryLoad, 11 cột + QR
// ============================================================
(function () {
    "use strict";

    const API_BASE = "/api/inventory";
    const DB_KEY = "parentControlAssetQrCurrentDatabase";

    let inventoryPeriod = null;
    let inventoryWarehouse = null;
    let inventorySearch = null;
    let btnInventoryLoad = null;
    let inventoryTableBody = null;
    let inventoryTotalItems = null;
    let inventoryTotalBook = null;
    let inventoryCountedItems = null;
    let inventoryDifference = null;

    let currentItems = [];
    let isLoadingWarehouses = false;
    let isLoadingItems = false;

    function init() {
        inventoryPeriod = document.getElementById("inventoryPeriod");
        inventoryWarehouse = document.getElementById("inventoryWarehouse");
        inventorySearch = document.getElementById("inventorySearch");
        btnInventoryLoad = document.getElementById("btnInventoryLoad");
        inventoryTableBody = document.getElementById("inventoryTableBody");
        inventoryTotalItems = document.getElementById("inventoryTotalItems");
        inventoryTotalBook = document.getElementById("inventoryTotalBook");
        inventoryCountedItems = document.getElementById("inventoryCountedItems");
        inventoryDifference = document.getElementById("inventoryDifference");

        bindEvents();
        console.log("=== INVENTORY LIQUIDATION MODULE READY ===");
    }

    function bindEvents() {
        if (inventoryPeriod) {
            inventoryPeriod.addEventListener("change", handlePeriodChange);
        }
        if (inventoryWarehouse) {
            inventoryWarehouse.addEventListener("change", handleWarehouseChange);
        }
        if (btnInventoryLoad) {
            btnInventoryLoad.addEventListener("click", function () {
                loadItems();
            });
        }
        if (inventorySearch) {
            inventorySearch.addEventListener("keydown", function (e) {
                if (e.key === "Enter") {
                    e.preventDefault();
                    loadItems();
                }
            });
        }
    }

    // ========== PUBLIC (TSCĐ không đụng) ==========
    window.showInventoryLiquidation = function () {
        console.log("=== SHOW HÀNG HÓA ===");
        const section = document.getElementById("inventoryLiquidationSection");
        const asset = document.getElementById("assetLiquidationFilter");
        if (section) section.style.display = "block";
        if (asset) asset.style.display = "none";
        loadPeriods();
    };

    window.hideInventoryLiquidation = function () {
        const section = document.getElementById("inventoryLiquidationSection");
        if (section) section.style.display = "none";
    };

    function getDatabase() {
        if (typeof getCurrentDatabase === "function") {
            const db = getCurrentDatabase();
            if (db) return String(db).trim();
        }
        return (localStorage.getItem(DB_KEY) || "").trim();
    }

    // ========== KỲ ==========
    async function loadPeriods() {
        if (!inventoryPeriod) return;
        const database = getDatabase();
        if (!database) {
            inventoryPeriod.innerHTML = `<option value="">-- Chưa chọn Data --</option>`;
            inventoryPeriod.disabled = true;
            return;
        }
        inventoryPeriod.disabled = true;
        inventoryPeriod.innerHTML = `<option value="">Đang tải kỳ...</option>`;
        try {
            const url = `${API_BASE}/periods?database=${encodeURIComponent(database)}`;
            const res = await fetch(url, { cache: "no-store" });
            const data = await res.json();
            if (!res.ok || !data.success) throw new Error(data.message || "Lỗi tải kỳ");
            const periods = Array.isArray(data.periods) ? data.periods : [];
            inventoryPeriod.innerHTML = `<option value="">-- Chọn kỳ --</option>`;
            periods.forEach(function (p) {
                const opt = document.createElement("option");
                opt.value = p;
                opt.textContent = p;
                inventoryPeriod.appendChild(opt);
            });
            inventoryPeriod.disabled = periods.length === 0;
            resetWarehouse();
            clearTable();
        } catch (err) {
            console.error(err);
            inventoryPeriod.innerHTML = `<option value="">-- Lỗi tải kỳ --</option>`;
            inventoryPeriod.disabled = true;
            alert("Không tải được danh sách kỳ.\n\n" + err.message);
        }
    }

    async function handlePeriodChange() {
        resetWarehouse();
        clearTable();
        const period = (inventoryPeriod && inventoryPeriod.value || "").trim();
        if (!period) return;
        await loadWarehouses(period);
    }

    // ========== KHO ==========
    async function loadWarehouses(period) {
        if (!inventoryWarehouse || isLoadingWarehouses) return;
        const database = getDatabase();
        if (!database) {
            alert("Bạn chưa chọn Data SMILE.");
            return;
        }
        isLoadingWarehouses = true;
        inventoryWarehouse.disabled = true;
        inventoryWarehouse.innerHTML = `<option value="">Đang tải kho...</option>`;
        try {
            const url = `${API_BASE}/warehouses?database=${encodeURIComponent(database)}&period=${encodeURIComponent(period)}`;
            const res = await fetch(url, { cache: "no-store" });
            const data = await res.json();
            if (!res.ok || !data.success) throw new Error(data.message || "Lỗi tải kho");
            const warehouses = Array.isArray(data.warehouses) ? data.warehouses : [];
            inventoryWarehouse.innerHTML = `<option value="">-- Chọn kho --</option>`;
            warehouses.forEach(function (w) {
                const opt = document.createElement("option");
                opt.value = w;
                opt.textContent = w;
                inventoryWarehouse.appendChild(opt);
            });
            inventoryWarehouse.disabled = warehouses.length === 0;
            if (warehouses.length === 0) {
                inventoryWarehouse.innerHTML = `<option value="">-- Không có kho trong kỳ --</option>`;
            }
        } catch (err) {
            console.error(err);
            inventoryWarehouse.innerHTML = `<option value="">-- Lỗi tải kho --</option>`;
            inventoryWarehouse.disabled = true;
            alert("Không tải được danh sách kho.\n\n" + err.message);
        } finally {
            isLoadingWarehouses = false;
        }
    }

    function resetWarehouse() {
        if (!inventoryWarehouse) return;
        inventoryWarehouse.innerHTML = `<option value="">-- Chọn kho --</option>`;
        inventoryWarehouse.disabled = true;
    }

    async function handleWarehouseChange() {
        clearTable();
        const warehouse = (inventoryWarehouse && inventoryWarehouse.value || "").trim();
        if (!warehouse) return;
        await loadItems();
    }

    // ========== ITEMS ==========
    async function loadItems() {
        if (isLoadingItems) return;
        const database = getDatabase();
        const period = (inventoryPeriod && inventoryPeriod.value || "").trim();
        const warehouse = (inventoryWarehouse && inventoryWarehouse.value || "").trim();
        const search = (inventorySearch && inventorySearch.value || "").trim();

        if (!database) { alert("Bạn chưa chọn Data SMILE."); return; }
        if (!period) { alert("Vui lòng chọn kỳ."); return; }
        if (!warehouse) { alert("Vui lòng chọn kho."); return; }

        isLoadingItems = true;
        if (btnInventoryLoad) {
            btnInventoryLoad.disabled = true;
            btnInventoryLoad.textContent = "⏳ Đang tải...";
        }
        try {
            let url = `${API_BASE}/items?database=${encodeURIComponent(database)}&period=${encodeURIComponent(period)}&rvc=${encodeURIComponent(warehouse)}`;
            if (search) url += `&search=${encodeURIComponent(search)}`;
            const res = await fetch(url, { cache: "no-store" });
            const data = await res.json();
            if (!res.ok || !data.success) throw new Error(data.message || "Lỗi tải hàng hóa");
            currentItems = Array.isArray(data.items) ? data.items : [];
            renderItems(currentItems);
            updateSummary(currentItems);
        } catch (err) {
            console.error(err);
            currentItems = [];
            clearTable();
            alert("Không tải được danh sách hàng hóa.\n\n" + err.message);
        } finally {
            isLoadingItems = false;
            if (btnInventoryLoad) {
                btnInventoryLoad.disabled = false;
                btnInventoryLoad.textContent = "📋 Tải danh sách";
            }
        }
    }

    // ========== RENDER (11 cột + QR) ==========
    function renderItems(items) {
        if (!inventoryTableBody) return;
        inventoryTableBody.innerHTML = "";

        if (!items || items.length === 0) {
            inventoryTableBody.innerHTML = `
                <tr>
                    <td colspan="11" style="text-align:center;padding:30px;color:#6b7280;">
                        Không có hàng hóa trong kỳ và kho đã chọn.
                    </td>
                </tr>`;
            return;
        }

        items.forEach(function (item, index) {
            const bookQty = Number(item.bookQuantity ?? item.BookQuantity ?? 0);
            const countedQty = Number(item.countedQuantity ?? item.CountedQuantity ?? 0);
            const diff = countedQty - bookQty;
            const status = getStatus(bookQty, countedQty);

            const code = String(item.itemCode ?? item.ItemCode ?? "").trim();
            const name = item.itemName ?? item.ItemName ?? "";
            const unit = item.unitName ?? item.UnitName ?? item.unitCode ?? item.UnitCode ?? "";
            const warehouse = item.warehouse ?? item.Warehouse ?? "";
            const period = item.period ?? item.Period ?? "";

            const qrText = String(item.qrText || item.QrText || item.qrCode || item.QrCode || code || "").trim();
            const qrId = "inv-qr-" + index;

            const tr = document.createElement("tr");
            tr.innerHTML = `
                <td style="text-align:center;">${index + 1}</td>
                <td>${escapeHtml(period)}</td>
                <td>${escapeHtml(warehouse)}</td>
                <td><strong>${escapeHtml(code)}</strong></td>
                <td>${escapeHtml(name || "-")}</td>
                <td>${escapeHtml(unit)}</td>
                <td style="text-align:right;">${formatNumber(bookQty)}</td>
                <td style="text-align:center;">
                    <input type="number" step="any" min="0"
                           class="form-control inv-counted"
                           value="${countedQty}" data-book="${bookQty}"
                           style="width:90px;" />
                </td>
                <td class="inv-diff" style="text-align:right;">${formatNumber(diff)}</td>
                <td style="text-align:center; vertical-align:middle; padding:6px; min-width:80px;">
                    <div id="${qrId}"
                         style="display:inline-block;width:64px;height:64px;background:#fff;border:1px solid #e5e7eb;border-radius:6px;overflow:hidden;">
                    </div>
                </td>
                <td style="text-align:center;">
                    <span class="inv-status ${status.className}">${status.text}</span>
                </td>
            `;
            inventoryTableBody.appendChild(tr);

            // Vẽ QR
            if (qrText && typeof QRCode !== "undefined") {
                setTimeout(function () {
                    const el = document.getElementById(qrId);
                    if (!el) return;
                    try {
                        el.innerHTML = "";
                        new QRCode(el, { text: qrText, width: 60, height: 60 });
                    } catch (e) {
                        console.warn("QR fail:", code, e);
                        el.innerHTML = `<span style="font-size:10px;color:#9ca3af;">—</span>`;
                    }
                }, 20);
            } else {
                const el = document.getElementById(qrId);
                if (el) el.innerHTML = `<span style="color:#9ca3af;line-height:64px;">—</span>`;
            }

            const input = tr.querySelector(".inv-counted");
            if (input) {
                input.addEventListener("input", function () {
                    const counted = Number(this.value || 0);
                    const book = Number(this.dataset.book || 0);
                    const d = counted - book;
                    const st = getStatus(book, counted);
                    const diffEl = tr.querySelector(".inv-diff");
                    const statusEl = tr.querySelector(".inv-status");
                    if (diffEl) diffEl.textContent = formatNumber(d);
                    if (statusEl) {
                        statusEl.className = "inv-status " + st.className;
                        statusEl.textContent = st.text;
                    }
                    updateSummaryFromDom();
                });
            }
        });
    }

    function getStatus(book, counted) {
        if (counted === 0) return { text: "Chưa kiểm kê", className: "status-pending" };
        if (counted === book) return { text: "Đã kiểm kê", className: "status-ok" };
        return { text: "Có chênh lệch", className: "status-diff" };
    }

    function updateSummary(items) {
        if (!items) items = currentItems;
        let totalBook = 0, countedCount = 0, totalDiff = 0;
        items.forEach(function (item) {
            const book = Number(item.bookQuantity ?? item.BookQuantity ?? 0);
            const counted = Number(item.countedQuantity ?? item.CountedQuantity ?? 0);
            totalBook += book;
            totalDiff += (counted - book);
            if (counted > 0) countedCount++;
        });
        if (inventoryTotalItems) inventoryTotalItems.textContent = items.length;
        if (inventoryTotalBook) inventoryTotalBook.textContent = formatNumber(totalBook);
        if (inventoryCountedItems) inventoryCountedItems.textContent = countedCount;
        if (inventoryDifference) inventoryDifference.textContent = formatNumber(totalDiff);
    }

    function updateSummaryFromDom() {
        if (!inventoryTableBody) return;
        const rows = inventoryTableBody.querySelectorAll("tr");
        let totalBook = 0, countedCount = 0, totalDiff = 0, totalItems = 0;
        rows.forEach(function (row) {
            const input = row.querySelector(".inv-counted");
            if (!input) return;
            totalItems++;
            const book = Number(input.dataset.book || 0);
            const counted = Number(input.value || 0);
            totalBook += book;
            totalDiff += (counted - book);
            if (counted > 0) countedCount++;
        });
        if (inventoryTotalItems) inventoryTotalItems.textContent = totalItems;
        if (inventoryTotalBook) inventoryTotalBook.textContent = formatNumber(totalBook);
        if (inventoryCountedItems) inventoryCountedItems.textContent = countedCount;
        if (inventoryDifference) inventoryDifference.textContent = formatNumber(totalDiff);
    }

    function clearTable() {
        currentItems = [];
        if (inventoryTableBody) {
            inventoryTableBody.innerHTML = `
                <tr>
                    <td colspan="11" style="text-align:center;padding:30px;color:#6b7280;">
                        Chọn Kỳ và Kho rồi bấm Tải danh sách
                    </td>
                </tr>`;
        }
        updateSummary([]);
    }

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

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
})();