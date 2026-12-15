mergeInto(LibraryManager.library, {
  VillageExit: function () {
    window.dispatchEvent(new Event("village-exit"));
  }
});
