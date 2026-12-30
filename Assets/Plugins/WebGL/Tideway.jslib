mergeInto(LibraryManager.library, {
  TidewayPractice: function () {
    var p = new URLSearchParams(window.location.search).get("practice");
    return p === "2" ? 2 : p === "1" ? 1 : 0;
  },
  TidewayScreen: function (view, port, turn, chips, hint) {
    window.dispatchEvent(new CustomEvent("tideway:screen", {
      detail: { view: UTF8ToString(view), port: port, turn: turn, chips: chips, hint: hint }
    }));
  },
  TidewaySaveCsv: function (text, practice) {
    try {
      var content = UTF8ToString(text);
      var url = URL.createObjectURL(new Blob([content], { type: "text/csv;charset=utf-8" }));
      var download = document.createElement("a");
      download.href = url;
      download.download = (practice ? "tideway-practice-" : "tideway-") + Date.now() + ".csv";
      download.style.display = "none";
      document.body.appendChild(download);
      download.click();
      download.remove();
      setTimeout(function () { URL.revokeObjectURL(url); }, 30000);
      return 1;
    } catch (e) {
      console.warn("Tideway CSV download unavailable");
      return 0;
    }
  }
});
