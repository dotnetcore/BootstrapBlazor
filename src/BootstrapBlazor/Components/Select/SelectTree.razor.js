import Data from "../../modules/data.js"
import EventHandler from "../../modules/event-handler.js"
import Popover from "../../modules/base-popover.js"

export function init(id, invoke) {
    const el = document.getElementById(id)

    if (el == null) {
        return
    }

    const popover = Popover.init(el)
    const selectTree = {
        el,
        popover,
        shownEvent: popover.isPopover ? 'shown.bs.popover' : 'shown.bs.dropdown'
    }

    EventHandler.on(el, selectTree.shownEvent, () => {
        if (popover.toggleMenu.getAttribute('aria-busy') === 'true') {
            invoke.invokeMethodAsync('LoadItemsAsync')
        }
    })
    EventHandler.on(popover.toggleMenu, 'click', '.tree-node', e => {
        if (popover.isPopover) {
            popover.hide()
        }
        else {
            const dropdown = bootstrap.Dropdown.getInstance(popover.toggleElement)
            if (dropdown) {
                dropdown.hide()
            }
        }
    })
    Data.set(id, selectTree)
}

export function dispose(id) {
    const data = Data.get(id)
    if (data) {
        EventHandler.off(data.el, data.shownEvent)
        EventHandler.off(data.popover.toggleMenu, 'click', '.tree-node')
        Popover.dispose(data.popover)
    }
    Data.remove(id)
}
