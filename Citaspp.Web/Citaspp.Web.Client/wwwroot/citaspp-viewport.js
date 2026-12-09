(() => {
    const root = document.documentElement;
    const updateViewport = () => {
        const viewport = window.visualViewport;
        root.style.setProperty(
            "--app-visual-viewport-height",
            `${Math.round(viewport?.height ?? window.innerHeight)}px`);
        root.style.setProperty(
            "--app-visual-viewport-top",
            `${Math.round(viewport?.offsetTop ?? 0)}px`);
    };

    updateViewport();
    window.addEventListener("resize", updateViewport, { passive: true });
    window.visualViewport?.addEventListener("resize", updateViewport, { passive: true });
    window.visualViewport?.addEventListener("scroll", updateViewport, { passive: true });
})();
