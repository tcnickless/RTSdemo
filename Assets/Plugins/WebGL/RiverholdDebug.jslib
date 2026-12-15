mergeInto(LibraryManager.library, {
  RiverholdDebug_Publish: function (ptr) {
    try {
      window.__riverholdState = UTF8ToString(ptr);
    } catch (e) {}
  },
  RiverholdDebug_Log: function (ptr) {
    try {
      console.log("[Riverhold] " + UTF8ToString(ptr));
    } catch (e) {}
  }
});
