// ============================================================
// INVENTORY LIQUIDATION - HÀNG HÓA
// ============================================================

(function () {

    "use strict";


    // ========================================================
    // CONFIG
    // ========================================================

    const API_BASE =
        "/api/inventory";


    // ========================================================
    // ELEMENTS
    // ========================================================

    let inventoryFilter = null;

    let inventorySection = null;

    let inventoryPeriod = null;

    let inventoryWarehouse = null;

    let inventorySearch = null;

    let btnInventorySearch = null;

    let inventoryTableBody = null;


    // ========================================================
    // STATE
    // ========================================================

    let currentDatabase = "";

    let currentPeriod = "";

    let currentWarehouse = "";

    let currentItems = [];


    // ========================================================
    // INIT
    // ========================================================

    function initInventory() {

        inventoryFilter =
            document.getElementById(
                "inventoryLiquidationFilter"
            );


        inventorySection =
            document.getElementById(
                "inventoryLiquidationSection"
            );


        inventoryPeriod =
            document.getElementById(
                "inventoryPeriod"
            );


        inventoryWarehouse =
            document.getElementById(
                "inventoryWarehouse"
            );


        inventorySearch =
            document.getElementById(
                "inventorySearch"
            );


        btnInventorySearch =
            document.getElementById(
                "btnInventorySearch"
            );


        /*
         * QUAN TRỌNG:
         *
         * Hàng hóa dùng table body riêng.
         */

        inventoryTableBody =
            document.getElementById(
                "inventoryLiquidationTableBody"
            );


        console.log(
            "=== INVENTORY LIQUIDATION MODULE START ==="
        );


        bindEvents();

    }


    if (
        document.readyState ===
        "loading"
    ) {

        document.addEventListener(
            "DOMContentLoaded",
            initInventory
        );

    }
    else {

        initInventory();

    }


    // ========================================================
    // EVENTS
    // ========================================================

    function bindEvents() {

        if (inventoryPeriod) {

            inventoryPeriod.addEventListener(
                "input",
                handlePeriodInput
            );


            inventoryPeriod.addEventListener(
                "change",
                handlePeriodChange
            );


            inventoryPeriod.addEventListener(
                "keydown",
                handlePeriodKeyDown
            );

        }


        if (inventoryWarehouse) {

            inventoryWarehouse.addEventListener(
                "change",
                handleWarehouseChange
            );

        }


        if (btnInventorySearch) {

            btnInventorySearch.addEventListener(
                "click",
                function () {

                    loadInventoryItems();

                }
            );

        }


        if (inventorySearch) {

            inventorySearch.addEventListener(
                "keydown",
                function (event) {

                    if (
                        event.key !==
                        "Enter"
                    ) {

                        return;

                    }

                    event.preventDefault();

                    loadInventoryItems();

                }
            );

        }

    }


    // ========================================================
    // SHOW HÀNG HÓA
    // ========================================================

    window.showInventoryLiquidation =
        function () {

            console.log(
                "=== INVENTORY LIQUIDATION: HÀNG HÓA ==="
            );


            if (inventorySection) {

                inventorySection.style.display =
                    "block";

            }


            if (inventoryFilter) {

                inventoryFilter.style.display =
                    "grid";

            }


            /*
             * Reset kho.
             */

            resetWarehouse();


            /*
             * Không tự gọi API.
             *
             * Người dùng phải nhập kỳ.
             */

            if (inventoryPeriod) {

                inventoryPeriod.focus();

            }

        };


    // ========================================================
    // HIDE HÀNG HÓA
    // ========================================================

    window.hideInventoryLiquidation =
        function () {

            if (inventorySection) {

                inventorySection.style.display =
                    "none";

            }


            if (inventoryFilter) {

                inventoryFilter.style.display =
                    "none";

            }

        };


    // ========================================================
    // DATABASE
    // ========================================================

    function getDatabase() {

        /*
         * Ưu tiên hàm chung của Asset QR.
         */

        if (
            typeof getCurrentDatabase ===
            "function"
        ) {

            const database =
                getCurrentDatabase();

            if (database) {

                return database;

            }

        }


        /*
         * Fallback localStorage.
         */

        return localStorage.getItem(
            "parentControlAssetQrCurrentDatabase"
        ) || "";

    }


    // ========================================================
    // PERIOD INPUT
    // ========================================================

    function handlePeriodInput(event) {

        const input =
            event.target;


        input.value =
            input.value
                .replace(/\D/g, "")
                .substring(0, 6);


        /*
         * Khi sửa kỳ thì kho cũ không còn hợp lệ.
         */

        resetWarehouse();

        clearInventoryTable();

    }


    // ========================================================
    // PERIOD CHANGE
    // ========================================================

    async function handlePeriodChange() {

        const period =
            inventoryPeriod
                ? inventoryPeriod.value.trim()
                : "";


        if (
            !isValidPeriod(period)
        ) {

            resetWarehouse();

            clearInventoryTable();

            return;

        }


        currentPeriod =
            period;


        await loadInventoryWarehouses();

    }


    // ========================================================
    // PERIOD ENTER
    // ========================================================

    async function handlePeriodKeyDown(
        event
    ) {

        if (
            event.key !==
            "Enter"
        ) {

            return;

        }


        event.preventDefault();


        const period =
            inventoryPeriod
                ? inventoryPeriod.value.trim()
                : "";


        if (
            !isValidPeriod(period)
        ) {

            alert(
                "Kỳ phải có dạng YYYYMM."
            );

            return;

        }


        currentPeriod =
            period;


        await loadInventoryWarehouses();

    }


    // ========================================================
    // VALID PERIOD
    // ========================================================

    function isValidPeriod(period) {

        return /^\d{6}$/.test(
            period || ""
        );

    }


    // ========================================================
    // LOAD WAREHOUSES
    // ========================================================

    async function loadInventoryWarehouses() {

        const database =
            getDatabase();


        const period =
            inventoryPeriod
                ? inventoryPeriod.value.trim()
                : "";


        if (!database) {

            alert(
                "Bạn chưa chọn Data SMILE."
            );

            return;

        }


        if (
            !isValidPeriod(period)
        ) {

            alert(
                "Kỳ phải có dạng YYYYMM."
            );

            return;

        }


        currentDatabase =
            database;


        currentPeriod =
            period;


        resetWarehouse();


        inventoryWarehouse.disabled =
            true;


        inventoryWarehouse.innerHTML =
            `
            <option value="">
                Đang tải kho...
            </option>
            `;


        const url =
            API_BASE +
            "/warehouses" +
            "?database=" +
            encodeURIComponent(
                database
            ) +
            "&period=" +
            encodeURIComponent(
                period
            );


        console.log(
            "Load inventory warehouses:",
            url
        );


        try {

            const response =
                await fetch(url);


            const data =
                await response.json();


            console.log(
                "Inventory warehouses response:",
                data
            );


            if (
                !response.ok ||
                !data.success
            ) {

                throw new Error(
                    data.message ||
                    "Không lấy được danh sách kho."
                );

            }


            const warehouses =
                data.warehouses ||
                [];


            inventoryWarehouse.innerHTML =
                `
                <option value="">
                    -- Chọn kho --
                </option>
                `;


            warehouses.forEach(
                function (warehouse) {

                    const option =
                        document.createElement(
                            "option"
                        );


                    option.value =
                        warehouse;


                    option.textContent =
                        warehouse;


                    inventoryWarehouse
                        .appendChild(
                            option
                        );

                }
            );


            if (
                warehouses.length ===
                0
            ) {

                inventoryWarehouse.innerHTML =
                    `
                    <option value="">
                        -- Không có kho trong kỳ --
                    </option>
                    `;


                inventoryWarehouse.disabled =
                    true;


                return;

            }


            inventoryWarehouse.disabled =
                false;


            console.log(
                "Inventory warehouses loaded:",
                warehouses
            );

        }
        catch (error) {

            console.error(
                "Load inventory warehouses error:",
                error
            );


            inventoryWarehouse.innerHTML =
                `
                <option value="">
                    -- Lỗi tải kho --
                </option>
                `;


            inventoryWarehouse.disabled =
                true;


            alert(
                "Không tải được danh sách kho.\n\n" +
                error.message
            );

        }

    }


    // ========================================================
    // RESET WAREHOUSE
    // ========================================================

    function resetWarehouse() {

        if (
            !inventoryWarehouse
        ) {

            return;

        }


        inventoryWarehouse.innerHTML =
            `
            <option value="">
                -- Chọn kho --
            </option>
            `;


        inventoryWarehouse.disabled =
            true;


        currentWarehouse =
            "";

    }


    // ========================================================
    // WAREHOUSE CHANGE
    // ========================================================

    function handleWarehouseChange() {

        const warehouse =
            inventoryWarehouse
                ? inventoryWarehouse.value
                : "";


        if (!warehouse) {

            currentWarehouse =
                "";

            clearInventoryTable();

            return;

        }


        currentWarehouse =
            warehouse;


        loadInventoryItems();

    }


    // ========================================================
    // LOAD ITEMS
    // ========================================================

    async function loadInventoryItems() {

        const database =
            getDatabase();


        const period =
            inventoryPeriod
                ? inventoryPeriod.value.trim()
                : "";


        const warehouse =
            inventoryWarehouse
                ? inventoryWarehouse.value
                : "";


        const search =
            inventorySearch
                ? inventorySearch.value.trim()
                : "";


        if (!database) {

            alert(
                "Bạn chưa chọn Data SMILE."
            );

            return;

        }


        if (
            !isValidPeriod(period)
        ) {

            alert(
                "Kỳ phải có dạng YYYYMM."
            );

            return;

        }


        if (!warehouse) {

            alert(
                "Vui lòng chọn kho."
            );

            return;

        }


        currentDatabase =
            database;


        currentPeriod =
            period;


        currentWarehouse =
            warehouse;


        const url =
            API_BASE +
            "/items" +
            "?database=" +
            encodeURIComponent(
                database
            ) +
            "&period=" +
            encodeURIComponent(
                period
            ) +
            "&rvc=" +
            encodeURIComponent(
                warehouse
            ) +
            "&search=" +
            encodeURIComponent(
                search
            );


        console.log(
            "Load inventory items:",
            url
        );


        setLoadingState(
            true
        );


        try {

            const response =
                await fetch(url);


            const data =
                await response.json();


            console.log(
                "Inventory items response:",
                data
            );


            if (
                !response.ok ||
                !data.success
            ) {

                throw new Error(
                    data.message ||
                    "Không tải được danh sách hàng hóa."
                );

            }


            currentItems =
                data.items ||
                [];


            renderInventoryItems(
                currentItems
            );

        }
        catch (error) {

            console.error(
                "Inventory items error:",
                error
            );


            clearInventoryTable();


            alert(
                "Không tải được danh sách hàng hóa.\n\n" +
                error.message
            );

        }
        finally {

            setLoadingState(
                false
            );

        }

    }


    // ========================================================
    // RENDER
    // ========================================================

    function renderInventoryItems(
        items
    ) {

        if (
            !inventoryTableBody
        ) {

            console.error(
                "Không tìm thấy #inventoryLiquidationTableBody."
            );

            return;

        }


        inventoryTableBody.innerHTML =
            "";


        if (
            !items ||
            items.length ===
            0
        ) {

            inventoryTableBody.innerHTML =
                `
                <tr>
                    <td
                        colspan="9"
                        style="text-align:center;">

                        Không có hàng hóa
                        trong kỳ và kho đã chọn.

                    </td>
                </tr>
                `;

            return;

        }


        items.forEach(
            function (item, index) {

                const itemCode =
                    item.itemCode ||
                    item.code ||
                    "";


                const itemName =
                    item.itemName ||
                    item.name ||
                    "";


                const warehouse =
                    item.warehouse ||
                    item.rvc ||
                    currentWarehouse ||
                    "";


                const bookQuantity =
                    Number(
                        item.bookQuantity ||
                        item.quantity ||
                        item.bookQty ||
                        0
                    );


                const countedQuantity =
                    Number(
                        item.slvQty ||
                        item.SLVQty ||
                        item.countedQuantity ||
                        0
                    );


                const difference =
                    countedQuantity -
                    bookQuantity;


                const row =
                    document.createElement(
                        "tr"
                    );


                row.dataset.code =
                    itemCode;


                row.innerHTML =
                    `
                    <td>
                        ${index + 1}
                    </td>

                    <td>
                        Hàng hóa
                    </td>

                    <td>
                        <strong>
                            ${escapeHtml(
                        itemCode
                    )}
                        </strong>
                    </td>

                    <td>
                        -
                    </td>

                    <td>
                        ${escapeHtml(
                        itemName
                    )}
                    </td>

                    <td>
                        ${escapeHtml(
                        warehouse
                    )}
                    </td>

                    <td class="text-right">
                        ${formatNumber(
                        bookQuantity
                    )}
                    </td>

                    <td class="text-right">

                        <input
                            type="number"
                            step="any"
                            min="0"
                            class="form-control inventory-slv"
                            value="${countedQuantity}"
                            data-code="${escapeHtml(
                        itemCode
                    )}"
                            style="width:100px;"
                        />

                    </td>

                    <td>

                        <span
                            class="inventory-status
                            ${countedQuantity ===
                        0
                        ? "inventory-status-chua"
                        : "inventory-status-ok"
                    }">

                            ${countedQuantity ===
                        0
                        ? "Chưa kiểm kê"
                        : "Đã kiểm kê"
                    }

                        </span>

                    </td>
                    `;


                inventoryTableBody
                    .appendChild(
                        row
                    );


                const input =
                    row.querySelector(
                        ".inventory-slv"
                    );


                if (input) {

                    input.addEventListener(
                        "change",
                        function () {

                            updateInventoryRow(
                                row,
                                bookQuantity,
                                Number(
                                    input.value ||
                                    0
                                )
                            );

                        }
                    );

                }

            }
        );

    }


    // ========================================================
    // UPDATE ROW
    // ========================================================

    function updateInventoryRow(
        row,
        bookQuantity,
        countedQuantity
    ) {

        const status =
            row.querySelector(
                ".inventory-status"
            );


        if (!status) {

            return;

        }


        if (
            countedQuantity ===
            0
        ) {

            status.textContent =
                "Chưa kiểm kê";


            status.className =
                "inventory-status inventory-status-chua";

            return;

        }


        if (
            countedQuantity ===
            bookQuantity
        ) {

            status.textContent =
                "Đã kiểm kê";


            status.className =
                "inventory-status inventory-status-ok";

        }
        else {

            status.textContent =
                "Có chênh lệch";


            status.className =
                "inventory-status inventory-status-diff";

        }

    }


    // ========================================================
    // CLEAR
    // ========================================================

    function clearInventoryTable() {

        currentItems =
            [];


        if (
            inventoryTableBody
        ) {

            inventoryTableBody.innerHTML =
                `
                <tr>
                    <td
                        colspan="9"
                        style="text-align:center;">

                        Vui lòng nhập Kỳ
                        và chọn Kho.

                    </td>
                </tr>
                `;

        }

    }


    // ========================================================
    // LOADING
    // ========================================================

    function setLoadingState(
        loading
    ) {

        if (
            btnInventorySearch
        ) {

            btnInventorySearch.disabled =
                loading;

        }

        if (
            inventoryWarehouse
        ) {

            inventoryWarehouse.disabled =
                loading;

        }

    }


    // ========================================================
    // FORMAT
    // ========================================================

    function formatNumber(
        value
    ) {

        return Number(
            value || 0
        ).toLocaleString(
            "vi-VN",
            {
                minimumFractionDigits: 0,
                maximumFractionDigits: 4
            }
        );

    }


    // ========================================================
    // HTML SAFE
    // ========================================================

    function escapeHtml(
        value
    ) {

        return String(
            value ?? ""
        )
            .replaceAll(
                "&",
                "&amp;"
            )
            .replaceAll(
                "<",
                "&lt;"
            )
            .replaceAll(
                ">",
                "&gt;"
            )
            .replaceAll(
                '"',
                "&quot;"
            )
            .replaceAll(
                "'",
                "&#039;"
            );

    }

})();