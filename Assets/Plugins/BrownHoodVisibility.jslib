mergeInto(LibraryManager.library, {
    TBH_HasRewardBindings: function () {
        return typeof window['showRewarded'] === 'function' &&
            typeof window['getIsRewardedSupported'] === 'function' &&
            typeof window['getRewardedPlacement'] === 'function' ? 1 : 0;
    },

    TBH_CanNotifyPlatform: function () {
        var platform = window['brownHoodBridge'];
        return platform && platform['canNotify']() ? 1 : 0;
    },

    TBH_GameplayCanvas: function (active) {
        var canvas = Module['canvas'];
        canvas.dataset.gameplay = active ? 'on' : 'off';
        return canvas.dataset.touch === 'off' ? 0 : 1;
    },

    TBH_StartVisibilityWatch: function () {
        return window['brownHoodBridge']['connect']();
    },

    TBH_ConsumeHidden: function () {
        return window['brownHoodBridge']['consumeHidden']() ? 1 : 0;
    },

    TBH_StopVisibilityWatch: function () {
        window['brownHoodBridge']['dispose']();
    }
});
