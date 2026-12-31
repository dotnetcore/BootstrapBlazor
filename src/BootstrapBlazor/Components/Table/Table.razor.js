export { getResponsive } from '../../modules/responsive.js'
import { copy, drag, getDescribedElement, getOuterHeight, getWidth, hackTooltip, isVisible } from '../../modules/utility.js'
import browser from '../../modules/browser.min.mjs'
import Data from '../../modules/data.js'
import EventHandler from '../../modules/event-handler.js'
import Popover from "../../modules/base-popover.js"

export async function init(id, invoke, options) {
    const el = document.getElementById(id)
    if (el === null) {
        return
    }
    const table = {
        el,
        invoke,
        options,
        handlers: {}
    }
    Data.set(id, table)
    setTooltip(table)
    await reset(id)
}

export async function reset(id) {
    const table = Data.get(id)
    if (table === null) {
        return;
    }

    if (table.minWidthObserver) {
        table.minWidthObserver.disconnect();
        table.minWidthObserver = null;
    }
    if (table.minWidthRaf) {
        cancelAnimationFrame(table.minWidthRaf);
        table.minWidthRaf = null;
    }
    table.autoColumns = [];

    table.columns = [];
    table.tables = [];
    table.dragColumns = [];
    table.thead = null;
    table.toolbar = null;
    table.pages = null;

    const shim = [...table.el.children].find(i => i.classList.contains('table-shim'))
    if (shim !== void 0) {
        table.shim = shim;
        table.thead = [...shim.children].find(i => i.classList.contains('table-fixed-header'))
        table.isResizeColumn = shim.classList.contains('table-resize')
        if (table.thead) {
            table.isExcel = table.thead.firstElementChild.classList.contains('table-excel')
            table.body = [...shim.children].find(i => i.classList.contains('table-fixed-body'))
            table.isDraggable = table.thead.firstElementChild.classList.contains('table-draggable')
            table.tables.push(table.thead.firstElementChild)
            table.tables.push(table.body.firstElementChild)
            table.scrollWidth = parseFloat(table.body.style.getPropertyValue('--bb-scroll-width'));
            await fixHeader(table);

            EventHandler.on(table.body, 'scroll', () => {
                const left = table.body.scrollLeft
                table.thead.scrollTo(left, 0)
            });

            if (window.ResizeObserver) {
                table.minWidthObserver = new ResizeObserver(() => {
                    if (table.minWidthRaf) {
                        cancelAnimationFrame(table.minWidthRaf);
                    }
                    table.minWidthRaf = requestAnimationFrame(() => {
                        table.minWidthRaf = null;
                        applyColumnMinWidth(table);
                        syncFixedScrollWidth(table);
                    });
                });
                table.minWidthObserver.observe(table.body);
            }
        }
        else {
            table.isExcel = shim.firstElementChild.classList.contains('table-excel')
            table.isDraggable = shim.firstElementChild.classList.contains('table-draggable')
            table.tables.push(shim.firstElementChild)
        }

        if (table.options.enableKeyboardNavigationCell === true && table.isExcel) {
            setExcelKeyboardListener(table)
        }

        if (table.isResizeColumn) {
            setResizeListener(table)
        }

        if (table.isDraggable) {
            setDraggable(table)
        }

        setCopyColumn(table)
    }

    // popover
    const toolbar = [...table.el.children].find(i => i.classList.contains('table-toolbar'))
    if (toolbar) {
        const right = toolbar.querySelector('.table-column-right')
        if (right) {
            setToolbarDropdown(table, right)
        }
        table.toolbar = toolbar;
    }

    table.pages = [...table.el.children].find(i => i.classList.contains('nav-pages'));

    setColumnToolboxListener(table);

    if (isVisible(table.el) === false) {
        table.loopCheckHeightHandler = requestAnimationFrame(() => check(table));
        return;
    }

    if (table.thead) {
        setColSize(table, table.options);
    }
}

export async function fitAllColumnWidth(id) {
    const table = Data.get(id);
    if (!table?.tables?.length) {
        return;
    }

    await autoFitColumnWidths(table, getResizableColumns(table), "*");
}

export async function switchCardView(id) {
    const table = Data.get(id);

    if (table) {
        destroyTable(table);
    }
}

export function dispose(id) {
    const table = Data.get(id)
    Data.remove(id);

    table?.handlers.disposeTooltips()
    destroyTable(table);
}

const destroyTable = table => {
    if (table) {
        if (table.loopCheckHeightHandler) {
            cancelAnimationFrame(table.loopCheckHeightHandler);
        }
        if (table.minWidthObserver) {
            table.minWidthObserver.disconnect();
            table.minWidthObserver = null;
        }
        if (table.minWidthRaf) {
            cancelAnimationFrame(table.minWidthRaf);
        }
        if (table.thead) {
            EventHandler.off(table.body, 'scroll')
        }

        if (table.options.enableKeyboardNavigationCell === true && table.isExcel) {
            EventHandler.off(table.el, 'keydown')
        }

        disposeColumnDrag(table.columns)
        disposeDragColumns(table.dragColumns)

        if (table.el) {
            EventHandler.off(table.el, 'click', '.col-copy');
        }

        if (table.handlers.setResizeHandler) {
            EventHandler.off(document, 'click', table.handlers.setResizeHandler);
        }
        if (table.handlers.setColumnToolboxHandler) {
            EventHandler.off(document, 'click', table.handlers.setColumnToolboxHandler);
        }
        if (table.popovers) {
            table.popovers.forEach(p => {
                Popover.dispose(p)
            })
        }
    }
}

const setColumnToolboxListener = table => {
    const header = table.tables[0];
    if (header) {
        const toolbox = header.querySelector('.toolbox-icon')
        if (toolbox) {
            table.handlers.setColumnToolboxHandler = e => {
                const target = e.target;
                if (target.closest('.popover-table-column-toolbox')) {
                    return;
                }

                [...header.querySelectorAll('.toolbox-icon')].forEach(toolbox => {
                    const popover = bootstrap.Popover.getInstance(toolbox);
                    if (popover && popover._isShown()) {
                        popover.hide();
                    }
                });
            }
            EventHandler.on(document, 'click', table.handlers.setColumnToolboxHandler);
        }
    }
}

const check = table => {
    const el = table.el;
    if (isVisible(el) === false) {
        table.loopCheckHeightHandler = requestAnimationFrame(() => check(table));
    }
    else {
        if (table.loopCheckHeightHandler > 0) {
            cancelAnimationFrame(table.loopCheckHeightHandler);
            delete table.loopCheckHeightHandler;
        }
    }
};

const setBodyHeight = table => {
    const el = table.el
    const children = [...el.children]
    const search = children.find(i => i.classList.contains('table-search'))
    table.search = search;

    let searchHeight = 0
    if (search) {
        searchHeight = getOuterHeight(search)
    }

    const pagination = children.find(i => i.classList.contains('nav-pages'))
    let paginationHeight = 0
    if (pagination) {
        paginationHeight = getOuterHeight(pagination)
    }

    const toolbar = children.find(i => i.classList.contains('table-toolbar'))
    let toolbarHeight = 0
    if (toolbar) {
        toolbarHeight = getOuterHeight(toolbar)
    }

    const bodyHeight = paginationHeight + toolbarHeight + searchHeight;
    const card = children.find(i => i.classList.contains('table-card'))
    if (card) {
        card.style.height = `calc(100% - ${bodyHeight}px)`
    }
    else {
        const body = table.body ?? table.tables[0];
        if (bodyHeight > 0 && body && body.parentNode) {
            body.parentNode.style.height = `calc(100% - ${bodyHeight}px)`
        }
        let headerHeight = 0
        if (table.thead) {
            headerHeight = getOuterHeight(table.thead)
        }
        if (headerHeight > 0) {
            body.style.height = `calc(100% - ${headerHeight}px)`
        }
    }
}

const fixHeader = async table => {
    const el = table.el
    const fs = el.querySelector('.fixed-scroll')

    if (fs) {
        let prev = fs.previousElementSibling
        while (prev) {
            if (prev.classList.contains('fixed-right') && !prev.classList.contains('modified')) {
                let margin = prev.style.right
                margin = margin.replace('px', '')
                const b = await browser.getInfo();
                if (b.device !== 'Desktop') {
                    margin = (parseFloat(margin) - table.scrollWidth) + 'px'
                }
                prev.classList.add('modified')
                prev.style.right = margin
                prev = prev.previousElementSibling
            }
            else {
                break
            }
        }
    }
}

const setExcelKeyboardListener = table => {
    const KeyCodes = {
        TAB: 9,
        ENTER: 13,
        SHIFT: 16,
        CTRL: 17,
        ALT: 18,
        ESCAPE: 27,
        SPACE: 32,
        PAGE_UP: 33,
        PAGE_DOWN: 34,
        END: 35,
        HOME: 36,
        LEFT_ARROW: 37,
        UP_ARROW: 38,
        RIGHT_ARROW: 39,
        DOWN_ARROW: 40
    }

    const setFocus = target => {
        const handler = setTimeout(function () {
            clearTimeout(handler);
            if (target.focus) {
                target.focus();
            }
            if (target.select) {
                target.select();
            }
        }, 10);
    }

    const activeCell = (cells, index) => {
        let ret = false;
        const td = cells[index];
        const target = td.querySelector('.form-control:not([readonly])');
        if (target) {
            setFocus(target);
            ret = true;
        }
        return ret;
    }

    const moveCell = (input, keyCode) => {
        const td = input.closest('td');
        const tr = td.parentNode;
        let cells = [...tr.children];
        let index = cells.indexOf(td);
        if (keyCode === KeyCodes.LEFT_ARROW) {
            while (--index >= 0) {
                if (activeCell(cells, index)) {
                    break;
                }
            }
        }
        else if (keyCode === KeyCodes.RIGHT_ARROW) {
            while (++index < cells.length) {
                if (activeCell(cells, index)) {
                    break;
                }
            }
        }
        else if (keyCode === KeyCodes.UP_ARROW) {
            let nextRow = tr.previousElementSibling;
            while (nextRow) {
                cells = nextRow.children;
                if (cells) {
                    if (activeCell(cells, index)) {
                        break;
                    }
                    else {
                        nextRow = nextRow.previousElementSibling;
                    }
                }
            }
        }
        else if (keyCode === KeyCodes.DOWN_ARROW) {
            let nextRow = tr.nextElementSibling;
            while (nextRow) {
                cells = nextRow.children;
                if (cells) {
                    if (activeCell(cells, index)) {
                        break;
                    }
                    else {
                        nextRow = nextRow.nextElementSibling;
                    }
                }
            }
        }
    }

    const getCaretPosition = element => {
        let result = -1;
        const startPosition = element.selectionStart;
        const endPosition = element.selectionEnd;
        if (startPosition === endPosition) {
            if (startPosition === element.value.length)
                result = 1;
            else if (startPosition === 0) {
                result = 0;
            }
        }
        return result;
    }

    EventHandler.on(table.el, 'keydown', e => {
        switch (e.keyCode) {
            case KeyCodes.UP_ARROW:
            case KeyCodes.LEFT_ARROW:
                if (getCaretPosition(e.target) === 0) {
                    moveCell(e.target, e.keyCode)
                }
                break
            case KeyCodes.DOWN_ARROW:
            case KeyCodes.RIGHT_ARROW:
                if (getCaretPosition(e.target) === 1) {
                    moveCell(e.target, e.keyCode)
                }
                break
        }
    })
}

const setResizeListener = table => {
    if (table.options.showColumnWidthTooltip) {
        table.handlers.setResizeHandler = e => {
            const element = e.target;
            const tips = element.closest('.table-resizer-tips');
            if (tips) {
                return;
            }

            closeAllTips(table.columns, null);
        }
        EventHandler.on(document, 'click', table.handlers.setResizeHandler);
    }

    disposeColumnDrag(table.columns)
    table.columns = []

    if (table.tables.length === 0) {
        return;
    }

    const eff = (col, toggle) => {
        const th = getColumnHeader(col)
        if (th.parentNode === null) {
            EventHandler.off(col, 'click')
            EventHandler.off(col, 'mousedown')
            EventHandler.off(col, 'touchstart')

            table.tables.forEach(t => {
                const cells = t.querySelectorAll('.border-resize');
                cells.forEach(c => c.classList.remove('border-resize'))
            })

            return
        }

        if (toggle) th.classList.add('border-resize')
        else th.classList.remove('border-resize')

        const index = [].indexOf.call(th.parentNode.children, th);
        table.tables.forEach(t => {
            const body = [...t.children].find(i => i.nodeName === 'TBODY')
            if (body) {
                const rows = [...body.children].filter(i => i.nodeName === 'TR')
                rows.forEach(row => {
                    if (!row.classList.contains('is-detail')) {
                        const td = row.children.item(index);
                        if (td) {
                            if (toggle) td.classList.add('border-resize')
                            else {
                                td.classList.remove('border-resize')
                                if (td.classList.length === 0) {
                                    td.removeAttribute('class')
                                }
                            }
                        }
                    }
                })
            }
        })
        return index
    }

    let colWidth = 0
    let tableWidth = 0
    let colIndex = 0
    let originalX = 0

    const columns = getResizableColumns(table);
    columns.forEach(col => {
        table.columns.push(col)
        EventHandler.on(col, 'click', e => e.stopPropagation());
        EventHandler.on(col, 'dblclick', async e => {
            e.preventDefault();
            e.stopPropagation();
            await autoFitColumnWidths(table, [col], getColumnName(col));
        });

        setColumnResizingListen(table, col);
        drag(col,
            e => {
                stopAutoColumnWidth(table);
                colIndex = eff(col, true)
                const tableEl = col.closest('table')
                const currentCol = tableEl.querySelectorAll('colgroup col')[colIndex]
                const width = currentCol.style.width
                if (width) {
                    colWidth = parseInt(width)
                }
                else {
                    colWidth = getResizableColumnWidth(col);
                }
                tableWidth = getWidth(tableEl);
                originalX = e.clientX ?? e.touches[0].clientX
            },
            e => {
                const eventX = e.clientX ?? e.changedTouches[0].clientX
                const marginX = eventX - originalX
                table.tables.forEach(t => {
                    const group = [...t.children].find(i => i.nodeName === 'COLGROUP')
                    let calcColWidth = colWidth + marginX;
                    if (calcColWidth < 5) {
                        calcColWidth = 5;
                    }
                    if (group) {
                        const curCol = group.children.item(colIndex)
                        curCol.style.setProperty('width', `${calcColWidth}px`);
                        const tableEl = curCol.closest('table')
                        let width = tableWidth + marginX
                        if (t.closest('.table-fixed-body')) {
                            width = width - table.scrollWidth;
                        }
                        tableEl.setAttribute('style', `width: ${width}px;`)

                        resetColumnWidthTips(table, col);

                        const header = getColumnHeader(col);
                        if (header.classList.contains('fixed')) {
                            resizeNextFixedColumnWidth(header, getWidth(header));
                        }
                    }

                    const tbody = [...t.children].find(i => i.nodeName === 'TBODY');
                    if (tbody) {
                        const rows = [...tbody.children].filter(i => i.nodeName === 'TR');
                        rows.forEach(row => {
                            const header = row.children.item(colIndex);
                            if (header !== null && header.classList.contains('fixed')) {
                                resizeNextFixedColumnWidth(header, getWidth(header));
                            }
                        });
                    }
                })
                syncFixedScrollWidth(table);
            },
            () => {
                eff(col, false)

                const state = getColumnStateObject(table);
                saveColumnStateToLocalstorage(table, state);

                const field = getColumnName(col);
                table.invoke.invokeMethodAsync(table.options.resizeColumnCallback, field, state);
            }
        )
    })
}

const resizeNextFixedColumnWidth = (col, width) => {
    if (col.classList.contains('fixed-right')) {
        const nextColumn = col.previousElementSibling;
        if (nextColumn.classList.contains('fixed')) {
            const right = parseFloat(col.style.getPropertyValue('right'));
            nextColumn.style.setProperty('right', `${right + width}px`);
            resizeNextFixedColumnWidth(nextColumn, getWidth(nextColumn));
        }
    }
    else if (col.classList.contains('fixed')) {
        const nextColumn = col.nextElementSibling;
        if (nextColumn.classList.contains('fixed')) {
            const left = parseFloat(col.style.getPropertyValue('left'));
            nextColumn.style.setProperty('left', `${left + width}px`);
            resizeNextFixedColumnWidth(nextColumn, getWidth(nextColumn));
        }
    }
}

const resetColumnWidthTips = (table, col) => {
    if (table.options.showColumnWidthTooltip) {
        const tip = bootstrap.Tooltip.getInstance(col);
        if (tip && tip._isShown()) {
            const inner = tip.tip.querySelector('.tooltip-inner');
            const tipText = getColumnTooltipTitle(table.options, getColumnHeader(col));
            inner.innerHTML = tipText;
            tip._config.title = tipText;
            tip.update();
        }
    }
}

const setColumnResizingListen = (table, col) => {
    if (table.options.showColumnWidthTooltip) {
        EventHandler.on(col, 'mouseenter', e => {
            closeAllTips(table.columns, e.target);
            const th = getColumnHeader(col);
            const tip = bootstrap.Tooltip.getOrCreateInstance(e.target, {
                title: getColumnTooltipTitle(table.options, th),
                trigger: 'manual',
                placement: 'top',
                customClass: 'table-resizer-tips'
            });
            if (!tip._isShown()) {
                tip.show();
            }
        });
    }
}

const getColumnTooltipTitle = (options, th) => {
    return `${options.columnWidthTooltipPrefix}${getWidth(th) | 0}px`;
}

const getColumnHeader = col => col.closest('th');

const getColumnName = col => getColumnHeader(col).getAttribute('data-bb-field');

const getResizableColumnWidth = col => getWidth(getColumnHeader(col)) | 0;

const getResizableColumns = table => [...table.tables[0].querySelectorAll(':scope > thead > tr > th > .col-resizer')];

const indexOfCol = col => {
    const th = getColumnHeader(col);
    const row = th.parentElement;
    return [...row.children].indexOf(th);
}

const autoFitColumnWidths = async (table, cols, field) => {
    if (cols.length === 0) {
        return;
    }

    stopAutoColumnWidth(table);
    const columns = cols.map(col => ({
        colIndex: indexOfCol(col),
        th: table.options.fitColumnWidthIncludeHeader ? getColumnHeader(col) : null
    }));
    const widths = measureColumnWidths(table, columns);

    let resized = false;
    columns.forEach(({ colIndex }, i) => {
        const { bodyWidth, headerWidth } = widths[i];
        const maxWidth = Math.max(bodyWidth, headerWidth);
        if (!(maxWidth > 0)) {
            return;
        }

        table.tables.forEach(table => {
            const colEl = table.querySelectorAll(':scope > colgroup > col')[colIndex];
            if (colEl) {
                colEl.style.setProperty('width', `${maxWidth}px`);
            }

            const th = table.querySelectorAll(':scope > thead > tr > th')[colIndex];
            if (th) {
                const span = th.querySelector('.table-text');
                span?.style.removeProperty('width');
            }

            const tableWidth = getTableWidth(table);
            table.style.setProperty('width', `${tableWidth}px`);
        });

        resetColumnWidthTips(table, cols[i]);
        resized = true;
    });

    if (resized) {
        syncFixedScrollWidth(table);
        const state = getColumnStateObject(table);
        saveColumnStateToLocalstorage(table, state);
        await table.invoke.invokeMethodAsync(table.options.resizeColumnCallback, field, state);
    }
}

const measureColumnWidths = (table, columns) => {
    if (columns.length === 0) {
        return [];
    }

    const body = table.thead ? table.tables[1] : table.tables[0];
    const rows = body.querySelectorAll(':scope > tbody > tr:not(.is-detail):not(.is-empty)');
    const cells = [];
    const ranges = columns.map(({ colIndex, th }) => {
        let headerPadding = 0;
        if (th) {
            const content = th.querySelector('.table-cell');
            cells.push(content ?? th);
            if (content) {
                headerPadding = getHorizontalPadding(getComputedStyle(th));
            }
        }

        const start = cells.length;
        for (const row of rows) {
            const cell = row.cells[colIndex];
            if (cell?.colSpan === 1) {
                cells.push(cell);
            }
        }
        return { hasHeader: !!th, headerPadding, start, end: cells.length };
    });

    const widths = measureCells(cells);
    return ranges.map(({ hasHeader, headerPadding, start, end }) => {
        let bodyWidth = 0;
        for (let i = start; i < end; i++) {
            bodyWidth = Math.max(bodyWidth, widths[i]);
        }
        const headerWidth = hasHeader ? widths[start - 1] + headerPadding : 0;
        return { bodyWidth, headerWidth };
    });
}

const formControlSelector = 'input.form-control:not([type="hidden"]), textarea.form-control';

const getHorizontalPadding = style => (parseFloat(style.getPropertyValue('padding-left')) || 0)
    + (parseFloat(style.getPropertyValue('padding-right')) || 0);

const getHorizontalWidth = style => {
    return getHorizontalPadding(style)
        + (parseFloat(style.getPropertyValue('border-left-width')) || 0)
        + (parseFloat(style.getPropertyValue('border-right-width')) || 0);
}

const createFormControlTextSpan = (control, style) => {
    const span = document.createElement('span');
    span.textContent = control.value || control.getAttribute('placeholder') || ' ';
    span.style.setProperty('white-space', 'pre');
    span.style.setProperty('display', 'inline-block');
    span.style.setProperty('position', 'absolute');
    span.style.setProperty('top', '0');
    span.style.setProperty('font-family', style.getPropertyValue('font-family'));
    span.style.setProperty('font-size', style.getPropertyValue('font-size'));
    span.style.setProperty('font-style', style.getPropertyValue('font-style'));
    span.style.setProperty('font-weight', style.getPropertyValue('font-weight'));
    span.style.setProperty('letter-spacing', style.getPropertyValue('letter-spacing'));
    span.style.setProperty('text-transform', style.getPropertyValue('text-transform'));
    return span;
}

const measureCells = cells => {
    if (cells.length === 0) {
        return [];
    }

    const container = document.createElement('div');
    Object.assign(container.style, {
        position: 'fixed', top: '0', left: '0', width: '100%', height: '0',
        visibility: 'hidden', overflow: 'hidden', contain: 'layout'
    });
    const controls = [];
    const items = cells.map(cell => {
        const clone = document.createElement('div');
        Object.assign(clone.style, { whiteSpace: 'nowrap', display: 'inline-block', position: 'absolute', top: '0' });
        for (const child of cell.children) {
            clone.appendChild(child.cloneNode(true));
        }
        container.appendChild(clone);

        const cloneControls = clone.querySelectorAll(formControlSelector);
        if (cloneControls.length) {
            cell.querySelectorAll(formControlSelector).forEach((control, i) => {
                const target = cloneControls[i];
                if (!target) {
                    return;
                }
                const style = getComputedStyle(control);
                const span = createFormControlTextSpan(control, style);
                target.value = control.value;
                container.appendChild(span);
                controls.push({ target, span, extraWidth: getHorizontalWidth(style) });
            });
        }
        return { clone, extraWidth: getHorizontalWidth(getComputedStyle(cell)) };
    });

    document.body.appendChild(container);
    try {
        // Read all text widths before resizing any cloned controls.
        const widths = controls.map(({ span, extraWidth }) => getWidth(span) + extraWidth);
        controls.forEach(({ target }, i) => {
            target.style.setProperty('width', `${widths[i]}px`, 'important');
            target.style.setProperty('min-width', '0', 'important');
            target.style.setProperty('flex', '0 0 auto', 'important');
        });
        return items.map(({ clone, extraWidth }) => (getWidth(clone) + extraWidth + 1) | 0);
    }
    finally {
        container.remove();
    }
}

const closeAllTips = (columns, self) => {
    columns.forEach(col => {
        const tip = bootstrap.Tooltip.getInstance(col);
        if (tip && col !== self) {
            if (tip._isShown()) {
                tip.hide();
            }
        }
    })
}

const setCopyColumn = table => {
    const copyCellValue = td => {
        let ret;
        let input = td.querySelector('.datetime-picker-input')
        if (input === null) {
            input = td.querySelector('.form-select')
        }
        if (input === null) {
            input = td.querySelector('.switch')
            if (input) {
                if (input.classList.contains('is-checked')) {
                    ret = 'True'
                }
                else {
                    ret = 'False'
                }
                return ret
            }
        }
        if (input) {
            ret = input.value
        }
        else {
            ret = td.textContent
        }
        return ret
    }

    const el = table.el
    EventHandler.on(el, 'click', '.col-copy', e => {
        e.stopPropagation();
        const index = e.delegateTarget.closest('th').cellIndex
        let rows
        if (table.thead) {
            rows = table.body.querySelectorAll('table > tbody > tr')
        }
        else if (el.querySelector('.table-fixed-column')) {
            rows = el.querySelectorAll('.table-scroll > .overflow-auto > table > tbody > tr:not(.is-detail)')
        }
        else {
            rows = el.querySelectorAll('.table-scroll > table > tbody > tr:not(.is-detail)')
        }

        let content = ''
        rows.forEach(row => {
            const td = row.cells[index]
            if (td && !row.classList.contains('is-detail')) {
                const v = copyCellValue(td)
                if (v !== null) {
                    content += `${v}\n`
                }
            }
        })
        copy(content)
        const span = e.delegateTarget.parentNode
        const tooltip = getDescribedElement(span)
        const tip = bootstrap.Tooltip.getInstance(span)
        if (tooltip) {
            tooltip.querySelector('.tooltip-inner').innerHTML = span.getAttribute('data-bb-title')
            tip.update()
        }

        const handler = window.setTimeout(() => {
            window.clearTimeout(handler)
            if (tooltip) {
                tooltip.querySelector('.tooltip-inner').innerHTML = span.getAttribute('data-bs-original-title')
                tip.update()
            }
        }, 1000);
    })
}

const disposeColumnDrag = columns => {
    (columns ?? []).forEach(col => {
        EventHandler.off(col, 'click');
        EventHandler.off(col, 'dblclick');
        EventHandler.off(col, 'mousedown');
        EventHandler.off(col, 'touchstart');
        EventHandler.off(col, 'mouseenter');

        const tip = bootstrap.Tooltip.getInstance(col);
        if (tip) {
            tip.dispose();
        }
    })
}

const setDraggable = table => {
    let dragItem = null;
    let index = 0
    table.dragColumns = [...table.tables[0].querySelectorAll('thead > tr > th')].filter(i => i.draggable)
    disposeDragColumns(table.dragColumns);
    table.dragColumns.forEach(col => {
        EventHandler.on(col, 'dragstart', e => {
            col.parentNode.classList.add('table-dragging')
            col.classList.add('table-drag')
            table.dragColumns = [...table.tables[0].querySelectorAll('thead > tr > th')].filter(i => i.draggable)
            index = table.dragColumns.indexOf(col)
            dragItem = col
            e.dataTransfer.effectAllowed = 'move'
        })
        EventHandler.on(col, 'dragend', () => {
            col.parentNode.classList.remove('table-dragging')
            dragItem.classList.remove('table-drag')
            table.dragColumns.forEach(i => {
                i.classList.remove('table-drag-over')
            })
            dragItem = null
        })
        EventHandler.on(col, 'drop', async e => {
            e.stopPropagation()
            e.preventDefault()
            if (table.options.dragColumnCallback) {
                const orginIndex = index;
                const currentIndex = table.dragColumns.indexOf(col);
                table.invoke.invokeMethodAsync(table.options.dragColumnCallback, orginIndex, currentIndex);
            }
            return false
        })
        EventHandler.on(col, 'dragenter', e => {
            e.preventDefault()
            if (dragItem !== col) {
                col.classList.add('table-drag-over')
            }
        })
        EventHandler.on(col, 'dragover', e => {
            e.preventDefault()
            if (dragItem !== col) {
                e.dataTransfer.dropEffect = 'move'
            }
            else {
                e.dataTransfer.dropEffect = 'none'
            }
            return false
        })
        EventHandler.on(col, 'dragleave', e => {
            e.preventDefault()
            col.classList.remove('table-drag-over')
        })
    })
}

const disposeDragColumns = columns => {
    (columns ?? []).forEach(col => {
        EventHandler.off(col, 'dragstart')
        EventHandler.off(col, 'dragend')
        EventHandler.off(col, 'drop')
        EventHandler.off(col, 'dragenter')
        EventHandler.off(col, 'dragover')
        EventHandler.off(col, 'dragleave')
    })
}

const setToolbarDropdown = (table, toolbar) => {
    table.popovers = [];
    [...toolbar.querySelectorAll('.dropdown-column, .dropdown-export')].forEach(dropdown => {
        const button = dropdown.querySelector('.dropdown-toggle')
        if (button.getAttribute('data-bs-toggle') === 'bb.dropdown') {
            table.popovers.push(Popover.init(dropdown, {
                isDisabled: () => false
            }))
        }
    })
}

export function getColumnStates(tableName) {
    const state = getColumnStateFromLocalstorage(tableName);
    if (state) {
        return state;
    }

    const columnWidthState = getColumnWidthState(tableName);
    if (columnWidthState) {
        removeColumnVisibleState(tableName);

        const columnVisibleStates = getColumnVisibleState(tableName);
        if (columnVisibleStates) {
            removeColumnWidthState(tableName);

            for (const item of columnWidthState.cols) {
                const { name } = item;
                const column = columnVisibleStates.find(i => i.name === name);
                if (column) {
                    item.visible = column.visible;
                }
                else {
                    item.visible = true;
                }
            }
        }

        return columnWidthState;
    }
}

const getColumnVisibleState = tableName => {
    const columnVisibleKey = `bb-table-column-visible-${tableName}`
    return getLocalStorageValue(columnVisibleKey);
}

const removeColumnVisibleState = tableName => {
    const columnVisibleKey = `bb-table-column-visible-${tableName}`
    localStorage.removeItem(columnVisibleKey);
}

const getColumnWidthState = tableName => {
    const columnWidthKey = `bb-table-column-width-${tableName}`
    return getLocalStorageValue(columnWidthKey);
}

const removeColumnWidthState = tableName => {
    const columnWidthKey = `bb-table-column-width-${tableName}`
    localStorage.removeItem(columnWidthKey);
}

export function clearColumnStates(tableName) {
    localStorage.removeItem(tableName);
    localStorage.removeItem(`bb-table-${tableName}`);
}

const getColumnStateFromLocalstorage = tableName => {
    let state = getLocalStorageValue(tableName);
    if (state === null) {
        const legacyKey = `bb-table-${tableName}`;
        state = getLocalStorageValue(legacyKey);
        if (state !== null) {
            localStorage.setItem(tableName, JSON.stringify(state));
            localStorage.removeItem(legacyKey);
        }
    }
    return state;
}

const saveColumnStateToLocalstorage = (table, state) => {
    const { options: { tableName } } = table;
    if (tableName) {
        const columnState = state ?? getColumnStateObject(table);
        localStorage.setItem(tableName, JSON.stringify(columnState));
    }
}

const getLocalStorageValue = key => {
    let result = null;
    const json = localStorage.getItem(key);
    if (json) {
        try {
            result = JSON.parse(json);
        }
        catch { }
    }

    return result;
}

const getColumnStateObject = table => {
    const cols = table.options.columnStates;
    if (cols !== void 0) {
        return {
            cols: cols.map(col => {
                return {
                    name: col.name,
                    width: getColumnWidth(col, table.columns),
                    visible: col.visible
                }
            }),
            table: getTableWidth(table.tables[0])
        };
    }

    return {
        cols: table.columns.map(col => {
            return {
                name: getColumnName(col),
                width: getResizableColumnWidth(col),
                visible: true
            }
        }),
        table: getTableWidth(table.tables[0])
    };
}

const getColumnWidth = (col, columns) => {
    const column = columns.find(i => getColumnName(i) === col.name);
    if (column) {
        const width = getResizableColumnWidth(column);
        return width > 0 ? width : null;
    }
    else if (col.width) {
        return col.width;
    }
    else {
        return null;
    }
}

const getTableWidth = table => {
    let tableWidth = 0;
    const colgroup = [...table.children].find(i => i.nodeName === 'COLGROUP');
    for (const col of colgroup.children) {
        const width = parseInt(col.dataset.bbScrollWidth ?? col.style.width);
        if (isNaN(width)) {
            tableWidth = null;
            break;
        }
        else {
            tableWidth += width;
        }
    }
    return (tableWidth ?? getWidth(table)) | 0;
}

const getColumnWidthStateObject = table => {
    const cols = table.columns
    const tableWidth = getWidth(table.tables[0]);
    return {
        cols: cols.map(col => {
            return { "width": getResizableColumnWidth(col), "name": getColumnName(col) }
        }),
        table: tableWidth | 0
    }
}

export function toggleLoadMask(id, method) {
    const table = Data.get(id)
    if (table) {
        const loader = [...table.el.children].find(el => el.classList.contains('table-loader'));
        if (method === 'show') {
            loader.classList.add('show')
        }
        else {
            loader.classList.remove('show')
        }
    }
}

export async function updateTableState(id, options) {
    const table = Data.get(id)
    if (table) {
        table.options.tableName = options.tableName;

        if (options.resetTable) {
            await reset(id);
            return;
        }

        if (options.resetColumns) {
            resetColumns(table, options);
        }
        else if (options.measureColumnMinWidth) {
            setColSize(table, options);
        }

        if (options.resetColumnListPopover) {
            resetColumnListPopover(table);
        }

        if (options.updateSortTooltip) {
            updateSortTooltip(table);
        }

        if (options.autoScrollLastSelectedRowToView) {
            scrollToRow(table, options.autoScrollVerticalAlign, options.scrollIntoViewBehavior);
        }
        else if (options.scrollToTop) {
            scrollToTop(table, options.scrollIntoViewBehavior);
        }
    }
}

const resetColumnListPopover = table => {
    const { toolbar } = table;
    if (toolbar) {
        const dropdown = toolbar.querySelector('.dropdown-column');
        if (dropdown) {
            const button = dropdown.querySelector('.dropdown-toggle');
            const dropdownToggle = bootstrap.Dropdown.getInstance(button);
            if (dropdownToggle) {
                dropdownToggle.dispose();
            }
            const p = table.popovers.find(i => i.el === dropdown);
            if (p) {
                table.popovers = table.popovers.filter(i => i !== p);
                Popover.dispose(p);
            }
            if (button.getAttribute('data-bs-toggle') === 'bb.dropdown') {
                table.popovers.push(Popover.init(dropdown, {
                    isDisabled: () => false
                }));
            }
        }
    }
}

const resetColumns = (table, options) => {
    setResizeListener(table);
    setColSize(table, options);

    const { columnStates, allowDragColumn } = options;
    const { options: { tableName } } = table;
    if (tableName) {
        table.options.columnStates = columnStates;
        saveColumnStateToLocalstorage(table);
    }

    if (allowDragColumn) {
        setDraggable(table);
    }
}

const setColSize = (table, options) => {
    if (!table.tables || table.tables.length === 0) {
        return;
    }
    const headerCollection = [...table.tables[0].querySelectorAll('thead > tr > th')];
    const columnMinWidth = table.options.columnMinWidth || 0;
    const autoColumns = [];
    options.columnStates.forEach(col => {
        if (col.width != null || col.visible === false) {
            return;
        }
        const th = headerCollection.find(i => i.getAttribute('data-bb-field') === col.name);
        if (th === void 0) {
            return;
        }
        const colIndex = headerCollection.indexOf(th);
        autoColumns.push({ colIndex, th, iconsWidth: getHeaderIconsWidth(th) });
    });
    const widths = measureColumnWidths(table, autoColumns);
    table.autoColumns = autoColumns.map(({ colIndex, iconsWidth }, i) => {
        const { bodyWidth, headerWidth } = widths[i];
        return { colIndex, minWidth: Math.max(headerWidth + iconsWidth, bodyWidth, columnMinWidth) | 0 };
    });
    applyColumnMinWidth(table);
    syncFixedScrollWidth(table);
}

const stopAutoColumnWidth = table => {
    if (table.minWidthRaf) {
        cancelAnimationFrame(table.minWidthRaf);
        table.minWidthRaf = null;
    }
    table.autoColumns = [];
}

const getHeaderIconsWidth = th => {
    let width = 0;
    th.querySelectorAll('.sort-icon, .filter-icon, .toolbox-icon, .col-copy').forEach(icon => {
        width += getWidth(icon);
    });
    return width;
}

const applyColumnMinWidth = table => {
    if (!table.thead || !table.body || !table.autoColumns || table.autoColumns.length === 0) {
        return;
    }
    setAutoColWidths(table, true);
    const compact = table.body.scrollWidth > table.body.clientWidth + 1;
    if (!compact) {
        setAutoColWidths(table, false);
    }
}

const setAutoColWidths = (table, apply) => {
    const colgroups = table.tables.map(t => t.querySelectorAll('colgroup col'));
    table.autoColumns.forEach(({ colIndex, minWidth }) => {
        const width = apply ? `${minWidth}px` : '';
        colgroups.forEach(cols => {
            const colEl = cols[colIndex];
            if (colEl) {
                colEl.style.width = width;
            }
        });
    });
}

const syncFixedScrollWidth = table => {
    if (!table.thead || !table.body || !table.tables || table.tables.length < 2) {
        return;
    }
    const scrollWidth = parseFloat(table.body.style.getPropertyValue('--bb-scroll-width'));
    if (!(scrollWidth >= 0)) {
        return;
    }
    table.scrollWidth = scrollWidth;
    const headerTable = table.tables[0];
    const bodyTable = table.tables[1];
    const headerCols = headerTable.querySelectorAll(':scope > colgroup > col');
    const bodyCols = bodyTable.querySelectorAll(':scope > colgroup > col');
    if (headerCols.length !== bodyCols.length + 1) {
        return;
    }
    const scrollCol = headerCols[headerCols.length - 1];
    let colsWidth = 0;
    let allFixed = bodyCols.length > 0;
    for (const col of bodyCols) {
        const w = parseFloat(col.style.width);
        if (!(w > 0)) {
            allFixed = false;
            break;
        }
        colsWidth += w;
    }
    const headerWidth = getWidth(headerTable);
    if (scrollWidth > 0 && allFixed && headerWidth > colsWidth + scrollWidth + 0.5) {
        const compensated = (scrollWidth * colsWidth) / (headerWidth - scrollWidth);
        scrollCol.style.width = `${compensated}px`;
        scrollCol.dataset.bbScrollWidth = `${scrollWidth}`;
    }
    else if (scrollCol.dataset.bbScrollWidth !== void 0) {
        scrollCol.style.width = `${scrollWidth}px`;
        delete scrollCol.dataset.bbScrollWidth;
    }
}

const setTooltip = table => {
    const tips = new Map();
    const disposeTip = target => {
        const entry = tips.get(target);
        if (!entry) {
            return;
        }
        tips.delete(target);
        target.removeEventListener('hidden.bs.tooltip', entry.onHidden);
        entry.tip.dispose();
        if (tips.size === 0) {
            observer.disconnect();
        }
    };

    const observer = new MutationObserver(() => {
        for (const target of [...tips.keys()]) {
            if (!table.el.contains(target)) {
                disposeTip(target);
            }
        }
    });

    const showTooltip = e => {
        const selector = e.type === 'focusin' ? '[data-bb-cell-tooltip]' : '[data-bb-header-tooltip], [data-bb-cell-tooltip]';
        const target = e.target.closest?.(selector);
        if (!target || tips.has(target) || target.closest('.table-container') !== table.el || !target.getAttribute('data-bs-original-title')) {
            return;
        }

        // 只在 Tooltip 展示期间观察父链，隐藏或节点移除后立即释放并断开观察器。
        for (let node = target.parentElement; node; node = node.parentElement) {
            observer.observe(node, { childList: true });
            if (node === table.el) {
                break;
            }
        }

        hackTooltip();
        const tip = new bootstrap.Tooltip(target, {
            sanitize: target.getAttribute('data-bs-sanitize') !== 'false',
            placement: () => target.getAttribute('data-bs-placement') || 'top',
            title: () => target.getAttribute('data-bs-original-title'),
            fallbackPlacements: ['top', 'right', 'bottom', 'left']
        });
        const onHidden = () => disposeTip(target);
        tips.set(target, { tip, onHidden });
        target.addEventListener('hidden.bs.tooltip', onHidden, { once: true });
        tip.show();
    };

    table.el.addEventListener('mouseover', showTooltip);
    table.el.addEventListener('focusin', showTooltip);
    table.handlers.disposeTooltips = () => {
        table.el.removeEventListener('mouseover', showTooltip);
        table.el.removeEventListener('focusin', showTooltip);
        for (const target of [...tips.keys()]) {
            disposeTip(target);
        }
        observer.disconnect();
    };
}

const updateSortTooltip = table => {
    const el = table.el
    const span = el.querySelector('.sortable .table-text[aria-describedby]')
    if (span) {
        const tooltip = getDescribedElement(span)
        if (tooltip) {
            tooltip.querySelector('.tooltip-inner').innerHTML = span.getAttribute('data-bs-original-title')
        }
    }
}

const scrollToRow = (table, align, options = { behavior: 'smooth' }) => {
    const el = table.el;
    if (el) {
        const selectedRow = getSelectedRow(el);
        if (selectedRow) {
            const row = selectedRow.closest('tr');
            if (row) {
                options.block = align;
                row.scrollIntoView(options);
            }
        }
    }
}

const getSelectedRow = element => {
    const rows = [...element.querySelectorAll('tr.active')];
    return rows.pop();
}

const scrollToTop = (table, behavior) => {
    const el = table.el;
    const scroll = el.querySelector('.scroll');
    if (scroll) {
        scroll.scrollTo({
            top: 0,
            left: 0,
            behavior: behavior
        });
    }
}
