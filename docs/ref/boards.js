// 元の文字盤図をMarkdownコードブロックとしてコピーする。外部通信は行わない。
(() => {
  "use strict";
  function fallbackCopy(text) {
    const previousFocus = document.activeElement;
    const selection = window.getSelection();
    const ranges = [];
    if (selection) for (let i = 0; i < selection.rangeCount; i++) ranges.push(selection.getRangeAt(i).cloneRange());
    const field = document.createElement("textarea");
    field.value = text;
    field.readOnly = true;
    field.style.cssText = "position:fixed;left:-9999px;top:0;";
    document.body.appendChild(field);
    try {
      field.select();
      if (!document.execCommand("copy")) throw new Error("copy unavailable");
    } finally {
      field.remove();
      if (previousFocus && previousFocus.focus) previousFocus.focus({preventScroll: true});
      if (selection) { selection.removeAllRanges(); ranges.forEach(range => selection.addRange(range)); }
    }
  }
  document.addEventListener("click", async event => {
    const button = event.target.closest && event.target.closest(".go-copy");
    if (!button) return;
    const figure = button.closest("figure");
    const code = figure && figure.querySelector(".go-text code");
    const status = button.parentElement.querySelector(".go-copy-status");
    if (!code || !status) return;
    const markdown = "```plaintext\n" + code.textContent.replace(/\r\n?/g, "\n").replace(/\n$/, "") + "\n```\n";
    button.disabled = true;
    status.textContent = "";
    try {
      let copied = false;
      if (window.isSecureContext && navigator.clipboard && navigator.clipboard.writeText) {
        try { await navigator.clipboard.writeText(markdown); copied = true; } catch (_) { /* ローカル表示などでは従来方式を試す。 */ }
      }
      if (!copied) fallbackCopy(markdown);
      status.textContent = "Markdown形式でコピーしました。";
    } catch (_) {
      status.textContent = "コピーできませんでした。「テキスト盤図」を開いて選択してください。";
      figure.querySelector(".go-text").open = true;
    } finally { button.disabled = false; }
  });
})();
