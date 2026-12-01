mergeInto(LibraryManager.library, {
    VortexBannersOpenUrlSameTab: function (url) {
        window.location.href = UTF8ToString(url);
    }
});
