mergeInto(LibraryManager.library, {
    TBH_StartVisibilityWatch: function () {
        if (Module['tbhVisibility']) return;
        var watch = { hidden: document.hidden, changed: function () {
            // A hidden tab may get no animation frames until it is visible again.
            if (document.hidden) watch.hidden = true;
        }};
        Module['tbhVisibility'] = watch;
        document.addEventListener('visibilitychange', watch.changed);
    },

    TBH_ConsumeHidden: function () {
        var watch = Module['tbhVisibility'];
        if (!watch) return 0;
        var blocked = watch.hidden || document.hidden;
        watch.hidden = false;
        return blocked ? 1 : 0;
    },

    TBH_StopVisibilityWatch: function () {
        var watch = Module['tbhVisibility'];
        if (!watch) return;
        document.removeEventListener('visibilitychange', watch.changed);
        delete Module['tbhVisibility'];
    }
});
