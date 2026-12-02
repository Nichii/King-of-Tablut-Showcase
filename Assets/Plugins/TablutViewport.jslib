// Use the canvas size in CSS pixels so the breakpoint matches the space inside the page or embed.
mergeInto(LibraryManager.library, {
    TablutCanvasWidth: function () {
        return Module.canvas.clientWidth;
    },

    TablutCanvasHeight: function () {
        return Module.canvas.clientHeight;
    }
});
