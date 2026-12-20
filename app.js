(function () {
  var btn = document.getElementById("copy-sha");
  var status = document.getElementById("copy-status");
  if (!btn) return;

  btn.addEventListener("click", function () {
    var sha = btn.getAttribute("data-sha") || "";
    if (!sha) return;

    function showCopied() {
      var orig = btn.textContent;
      btn.textContent = "Copied!";
      if (status) status.textContent = "SHA-256 checksum copied to clipboard.";
      window.setTimeout(function () {
        btn.textContent = orig;
      }, 2200);
    }

    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(sha).then(showCopied, function () {
        btn.textContent = "Select text below";
      });
    } else {
      var range = document.createRange();
      var codeEl = document.getElementById("sha-value");
      if (codeEl) {
        range.selectNodeContents(codeEl);
        var sel = window.getSelection();
        if (sel) {
          sel.removeAllRanges();
          sel.addRange(range);
        }
        try {
          if (document.execCommand("copy")) showCopied();
        } catch (e) {
          btn.textContent = "Select text below";
        }
      }
    }
  });
})();
