// Turns the site navigation into Windows Terminal tabs. A tab closes with its x button, as long as another stays
// open, and the + button lists the closed pages to open again, so every page has one tab at most. The open tabs
// live in sessionStorage, so they survive navigation like the tabs of one terminal window. Wide screens start with
// every page open, narrow ones with the current page alone. With a mouse, tabs reorder by drag and drop; touch
// keeps the swipe for scrolling the tab strip.
(() => {
    const nav = document.querySelector("body > header > nav");
    const list = nav?.querySelector(":scope > ul");

    if (!list) {
        return;
    }

    const storageKey = "pwsh-tabs";
    const alignKey = "pwsh-tabs-align";
    const pages = [...list.querySelectorAll(":scope > li > a")].map((link) => ({
        href: link.getAttribute("href"),
        title: link.textContent.trim(),
    }));
    const byHref = new Map(pages.map((page) => [page.href, page]));
    const current = list.querySelector('a[aria-current="page"]')?.getAttribute("href") ?? null;
    const wide = matchMedia("(min-width: 40.0625rem)").matches;
    const canDrag = matchMedia("(pointer: fine)").matches;
    let dragged = null;

    const readOpen = () => {
        try {
            const stored = JSON.parse(sessionStorage.getItem(storageKey));
            return Array.isArray(stored) ? stored.filter((href) => byHref.has(href)) : null;
        } catch {
            return null;
        }
    };

    const saveOpen = () => {
        try {
            sessionStorage.setItem(storageKey, JSON.stringify(open));
        } catch {
            // Without storage the tabs still work on this page, they just don't carry over.
        }
    };

    // Opening or closing a tab shows the end of the strip, also when it navigates, so the note survives the load.
    const alignEnd = () => {
        list.scrollLeft = list.scrollWidth;
    };

    const markAlignEnd = () => {
        try {
            sessionStorage.setItem(alignKey, "end");
        } catch {
            // Without storage the next page scrolls to its own tab instead.
        }
    };

    const takeAlignEnd = () => {
        try {
            const marked = sessionStorage.getItem(alignKey) === "end";
            sessionStorage.removeItem(alignKey);
            return marked;
        } catch {
            return false;
        }
    };

    let open = readOpen() ?? (wide ? pages.map((page) => page.href) : []);

    if (current && !open.includes(current)) {
        open.push(current);
    }

    if (open.length === 0) {
        open.push(pages[0].href);
    }

    saveOpen();

    const icon = (paths) => `<svg viewBox="0 0 24 24" aria-hidden="true">${paths}</svg>`;

    const newButton = document.createElement("button");
    newButton.type = "button";
    newButton.className = "tab-new";
    newButton.setAttribute("aria-label", "Open a page");
    newButton.setAttribute("aria-haspopup", "true");
    newButton.setAttribute("aria-expanded", "false");
    newButton.setAttribute("aria-controls", "tab-menu");
    newButton.innerHTML = icon('<line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/>');

    const menu = document.createElement("ul");
    menu.id = "tab-menu";
    menu.className = "tab-menu";
    menu.hidden = true;

    nav.append(newButton);
    document.body.append(menu);

    const closeTab = (href) => {
        if (open.length < 2) {
            return;
        }

        const index = open.indexOf(href);
        open.splice(index, 1);
        saveOpen();

        if (href === current) {
            markAlignEnd();
            location.href = open[Math.min(index, open.length - 1)];
            return;
        }

        render();
        alignEnd();
    };

    const setMenu = (visible) => {
        menu.hidden = !visible;
        newButton.setAttribute("aria-expanded", String(visible));

        if (!visible) {
            return;
        }

        const button = newButton.getBoundingClientRect();
        menu.style.top = `${button.bottom + 4}px`;
        menu.style.left = `${Math.max(8, Math.min(button.left, innerWidth - menu.offsetWidth - 8))}px`;
        menu.querySelector("a")?.focus();
    };

    function render() {
        list.replaceChildren(
            ...open.map((href) => {
                const page = byHref.get(href);
                const item = document.createElement("li");
                const link = document.createElement("a");
                link.href = href;
                link.textContent = page.title;

                if (href === current) {
                    link.setAttribute("aria-current", "page");
                }

                const close = document.createElement("button");
                close.type = "button";
                close.className = "tab-close";
                close.disabled = open.length < 2;
                close.title = close.disabled ? "The last tab stays open" : "";
                close.setAttribute("aria-label", `Close ${page.title}`);
                close.innerHTML = icon('<line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>');
                close.addEventListener("click", () => closeTab(href));

                // A link drags its URL by default, so the tab itself is the draggable element.
                if (canDrag) {
                    item.draggable = true;
                    item.dataset.href = href;
                    link.draggable = false;
                }

                item.append(link, close);
                return item;
            }),
        );

        const closed = pages.filter((page) => !open.includes(page.href));
        newButton.disabled = closed.length === 0;
        newButton.title = closed.length === 0 ? "Every page is open" : "";

        menu.replaceChildren(
            ...closed.map((page) => {
                const item = document.createElement("li");
                const link = document.createElement("a");
                link.href = page.href;
                link.textContent = page.title;
                link.addEventListener("click", () => {
                    open.push(page.href);
                    saveOpen();
                    markAlignEnd();
                });
                item.append(link);
                return item;
            }),
        );

        if (closed.length === 0) {
            setMenu(false);
        }
    }

    newButton.addEventListener("click", (event) => {
        event.stopPropagation();
        setMenu(menu.hidden);
    });

    document.addEventListener("click", (event) => {
        if (!menu.hidden && !menu.contains(event.target)) {
            setMenu(false);
        }
    });

    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && !menu.hidden) {
            setMenu(false);
            newButton.focus();
        }
    });

    addEventListener("resize", () => setMenu(false));

    const clearDrop = () => {
        for (const item of list.querySelectorAll("[data-drop]")) {
            item.removeAttribute("data-drop");
        }
    };

    list.addEventListener("dragstart", (event) => {
        const item = event.target.closest("li");

        if (!item?.dataset.href) {
            return;
        }

        dragged = item.dataset.href;
        event.dataTransfer.effectAllowed = "move";
        event.dataTransfer.setData("text/plain", byHref.get(dragged).title);
        item.classList.add("dragging");
        setMenu(false);
    });

    list.addEventListener("dragover", (event) => {
        if (!dragged) {
            return;
        }

        event.preventDefault();
        event.dataTransfer.dropEffect = "move";
        clearDrop();

        const item = event.target.closest("li");

        if (item && item.dataset.href !== dragged) {
            const box = item.getBoundingClientRect();
            item.dataset.drop = event.clientX < box.left + box.width / 2 ? "before" : "after";
        }

        const strip = list.getBoundingClientRect();

        if (event.clientX < strip.left + 40) {
            list.scrollLeft -= 12;
        } else if (event.clientX > strip.right - 40) {
            list.scrollLeft += 12;
        }
    });

    list.addEventListener("drop", (event) => {
        const target = list.querySelector("[data-drop]");

        if (!dragged || !target) {
            return;
        }

        event.preventDefault();
        open.splice(open.indexOf(dragged), 1);
        open.splice(open.indexOf(target.dataset.href) + (target.dataset.drop === "after" ? 1 : 0), 0, dragged);
        dragged = null;
        saveOpen();
        render();
    });

    list.addEventListener("dragleave", (event) => {
        if (!list.contains(event.relatedTarget)) {
            clearDrop();
        }
    });

    list.addEventListener("dragend", () => {
        dragged = null;
        clearDrop();
        list.querySelector(".dragging")?.classList.remove("dragging");
    });

    render();

    if (takeAlignEnd()) {
        alignEnd();
    } else {
        list.querySelector('a[aria-current="page"]')?.scrollIntoView({ block: "nearest", inline: "nearest" });
    }
})();

// Turns the "#" before every section heading into a link to that heading, which also copies its absolute URL.
// pwsh.css draws the "#" as plain text until the code below replaces it, and marks a copy with a comment after the
// heading.
(() => {
    const main = document.querySelector("main");

    if (main === null) {
        return;
    }

    for (const heading of main.querySelectorAll(":is(h2, h3, h4, h5, h6)[id]")) {
        const anchor = document.createElement("a");
        anchor.className = "heading-anchor";
        anchor.href = `#${heading.id}`;
        anchor.textContent = "#".repeat(Number(heading.tagName[1]) - 1);
        anchor.title = "Copy link";
        anchor.setAttribute("aria-label", `Copy link to ${heading.textContent.trim()}`);
        heading.prepend(anchor, " ");
    }

    let reset;

    main.addEventListener("click", async ({ target }) => {
        const anchor = target.closest("a.heading-anchor");

        if (anchor === null) {
            return;
        }

        try {
            // Undefined outside a secure context, so this throws there instead of claiming a copy that never
            // happened. The navigation runs either way, leaving an ordinary anchor link behind.
            await navigator.clipboard.writeText(anchor.href);
        } catch {
            return;
        }

        clearTimeout(reset);
        main.querySelector("[data-copied]")?.removeAttribute("data-copied");
        anchor.dataset.copied = "";
        reset = setTimeout(() => anchor.removeAttribute("data-copied"), 1500);
    });
})();
