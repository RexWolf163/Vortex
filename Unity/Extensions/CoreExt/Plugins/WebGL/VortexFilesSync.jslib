mergeInto(LibraryManager.library, {
    VortexFilesSync: function () {
        FS.syncfs(false, function (err) {
            if (err)
                console.error("[VortexFilesSync] " + err);
        });
    }
});
