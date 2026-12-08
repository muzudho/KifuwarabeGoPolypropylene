// 共通の見た目。既存記事の文字記号も読み替え、記事本文の再生成を不要にする。
const KfwBoardAppearance = (() => {
  const patternClasses = {"<": "go-match-black", ")": "go-match-white", "@": "go-match-either"};
  function patterns(root) {
    root.querySelectorAll(".go-pattern-symbol").forEach(mark => {
      const symbol = mark.dataset.patternSymbol || mark.textContent.trim();
      if (!patternClasses[symbol]) return;
      mark.dataset.patternSymbol = symbol;
      mark.classList.add(patternClasses[symbol]);
      // 読み上げと元盤図は保持し、見た目だけCSSで描く。
      mark.textContent = "";
    });
  }
  function dead(board, deadPoints) {
    const columns = "ABCDEFGHJKLMNOPQRST";
    const size = Number(board.dataset.boardSize);
    const coordinates = Array.from(board.querySelectorAll(".go-coordinate"), e => e.textContent.trim());
    const labels = coordinates.filter(s => /^[A-HJ-T]$/.test(s));
    const rows = coordinates.filter(s => /^\d+$/.test(s)).map(Number);
    const points = rows.flatMap(y => labels.map(x => (y - 1) * size + columns.indexOf(x)));
    const selected = new Set(deadPoints || []);
    board.querySelectorAll(".go-point").forEach((cell, i) => {
      const stone = cell.querySelector(".go-stone");
      if (!stone) return;
      stone.classList.toggle("go-dead", selected.has(points[i]));
      if (selected.has(points[i])) {
        stone.title = stone.classList.contains("go-black") ? "黒の死に石（記事の判定）" : "白の死に石（記事の判定）";
        stone.setAttribute("aria-label", stone.title);
      } else if (stone.title.includes("死に石")) {
        stone.removeAttribute("title"); stone.removeAttribute("aria-label");
      }
    });
  }
  patterns(document);
  document.querySelectorAll(".go-board").forEach(board => dead(board, JSON.parse(board.dataset.deadPoints || "[]")));
  document.querySelectorAll(".go-legend ul").forEach(list => {
    const item = document.createElement("li");
    item.textContent = "HTML盤図では、太い点線の黒・白の円が空点またはその色の石、白黒のまだら模様が黒石または白石を表します。半透明の石に反対色の太い×印が付いたものは、その図で死石と示した石です。死石の印はHTMLの注記で、コピーする盤図のx・oは石の色を表します。";
    list.appendChild(item);
  });
  return {patterns, dead};
})();

// 元の文字盤図をMarkdownコードブロックとしてコピーする。外部通信は行わない。
(() => {
  "use strict";
  const copyHint = "クリップボードにマークダウン式で盤図をコピーする";
  for (const button of document.querySelectorAll(".go-copy")) {
    const icon = document.createElement("span");
    icon.className = "go-copy-icon";
    icon.setAttribute("aria-hidden", "true");
    const hint = document.createElement("span");
    hint.className = "go-copy-hint";
    hint.setAttribute("aria-hidden", "true");
    hint.textContent = copyHint;
    button.setAttribute("aria-label", copyHint);
    button.classList.add("go-copy--icon");
    button.replaceChildren(icon, hint);
    button.addEventListener("keydown", event => {
      if (event.key === "Escape") button.classList.add("go-copy--hint-dismissed");
    });
    const resetHint = () => button.classList.remove("go-copy--hint-dismissed");
    button.addEventListener("focus", resetHint);
    button.addEventListener("pointerenter", resetHint);
  }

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
      status.textContent = "コピーできませんでした。ブラウザーのクリップボード権限を確認して、もう一度お試しください。";
    } finally { button.disabled = false; }
  });
})();

// 同じ棋譜を使う盤図では、ページ内の元データを一度だけ読む。
const goReplayRecords = new WeakMap();
function goReplayRecord(controls) {
  if (!controls) return null;
  const source = document.getElementById(controls.dataset.replaySource || controls.dataset.replayId || 'go-replay-data');
  if (!source) return null;
  if (!goReplayRecords.has(source)) goReplayRecords.set(source, JSON.parse(source.textContent));
  return goReplayRecords.get(source);
}

// 部分図の切断面を、実際の盤端とは異なる二重の波線で示す。
document.querySelectorAll('.go-board').forEach(board => {
  const figure = board.closest('figure');
  const controls = figure?.querySelector('.go-replay');
  const size = Number(board.dataset.boardSize) || goReplayRecord(controls)?.size;
  if (!size) return;
  board.dataset.boardSize ||= String(size);
  const coordinates = Array.from(board.querySelectorAll('.go-coordinate')).map(cell => cell.textContent.trim());
  const columns = 'ABCDEFGHJKLMNOPQRST';
  const labels = coordinates.filter(value => /^[A-HJ-T]$/.test(value));
  const rows = coordinates.filter(value => /^\d+$/.test(value)).map(Number);
  if (!labels.length || !rows.length) return;
  const edges = [
    ['left', '左', columns.indexOf(labels[0]) > 0],
    ['right', '右', columns.indexOf(labels.at(-1)) < size - 1],
    ['top', '上', Math.max(...rows) < size],
    ['bottom', '下', Math.min(...rows) > 1]
  ].filter(([, , cropped]) => cropped);
  if (!edges.length) return;
  for (const [side] of edges) {
    const marker = document.createElement('span');
    marker.className = `go-crop-edge go-crop-${side}`;
    marker.setAttribute('aria-hidden', 'true');
    board.appendChild(marker);
  }
  const note = document.createElement('p');
  note.className = 'go-crop-note';
  note.textContent = `部分図：${edges.map(([, label]) => label).join('・')}の先を省略しています。二重の波線は切り抜きの境界で、盤の端ではありません。`;
  board.closest('.go-scroll').after(note);
});

// 公開時に埋め込んだ検証済み盤面を再生する。ブラウザー内では囲碁のルールを再計算しない。
(() => {
  "use strict";
  const columns = "ABCDEFGHJKLMNOPQRST";
  document.querySelectorAll(".go-replay").forEach(controls => {
    const data = goReplayRecord(controls);
    if (!data) return;
    const figure = controls.closest("figure");
    const code = figure.querySelector(".go-text code");
    const board = figure.querySelector(".go-board");
    const cells = Array.from(board.querySelectorAll(".go-point"));
    const originalText = code.textContent;
    const originalCells = cells.map(cell => cell.innerHTML);
    const lines = originalText.split(/\r?\n/);
    const labels = lines[lines.length - 1].trim().split(/\s+/);
    const rows = lines.map(line => line.match(/^\s*(\d+)\s*\|/)).filter(Boolean).map(m => Number(m[1]));
    const points = rows.flatMap(row => labels.map(label => columns.indexOf(label) + data.size * (row - 1)));
    const origin = Number(controls.dataset.origin);
    const seek = controls.querySelector(".go-seek-input");
    // 解説範囲の指定を優先し、省略した端だけ棋譜の端まで再生する。
    const start = Number(controls.dataset.start ?? 0);
    const end = Number(controls.dataset.end ?? data.moves.length);
    seek.min = String(start);
    seek.max = String(end);
    const marks = Array.from(controls.querySelectorAll(".go-keyframe"));
    const keyStatus = controls.querySelector(".go-keyframe-status");
    const previous = controls.querySelector('[data-step="-1"]');
    const next = controls.querySelector('[data-step="1"]');
    const skipNotice = controls.querySelector(".go-skip-notice");
    const status = controls.querySelector(".go-replay-status");
    if (points.length !== cells.length) return;
    const coordinates = new Map([...board.querySelectorAll(".go-coordinate")].map(cell => [cell.textContent.trim(), cell]));
    let guideIndex = -1;
    let markMove;
    import('/assets/board-guide.js').then(({ createBoardGuide }) => {
      markMove = createBoardGuide({
        cells, columns: labels.length,
        files: labels.map(label => coordinates.get(label)),
        ranks: rows.map(row => coordinates.get(String(row))),
      });
      markMove(guideIndex);
    });
    function show(ply, skipped = false) {
      ply = Math.max(start, Math.min(end, ply));
      const state = data.frames[ply];
      const move = ply ? data.moves[ply - 1] : null;
      controls.dataset.ply = String(ply);
      if (ply === origin) {
        cells.forEach((cell, i) => { cell.innerHTML = originalCells[i]; });
        code.textContent = originalText;
      } else {
        const symbols = points.map(point => {
          const stone = state[point];
          return move && move.point === point && stone !== "." ? stone.toUpperCase() : stone;
        });
        cells.forEach((cell, i) => {
          const symbol = symbols[i];
          cell.replaceChildren();
          if (symbol === ".") return;
          const stone = document.createElement("span");
          stone.className = "go-stone go-" + (symbol.toLowerCase() === "x" ? "black" : "white") + (symbol === symbol.toUpperCase() ? " go-last" : "");
          cell.appendChild(stone);
        });
        const border = "   +" + "-".repeat(2 * labels.length + 1) + "+";
        code.textContent = border + "\n" + rows.map((row, i) => String(row).padStart(2, " ") + " | " + symbols.slice(i * labels.length, (i + 1) * labels.length).join(" ") + " |").join("\n") + "\n" + border + "\n     " + labels.join(" ");
      }
      KfwBoardAppearance.patterns(board);
      // 死石認定は局面ごとの注記。次のフレームへ勝手に引き継がない。
      const deadPoints = data.deadStones?.[String(ply)] ?? (ply === origin ? JSON.parse(board.dataset.deadPoints || "[]") : []);
      KfwBoardAppearance.dead(board, deadPoints);
      const moveIndex = points.indexOf(move?.point);
      guideIndex = moveIndex;
      markMove?.(moveIndex);
      const outside = move && move.point !== null && moveIndex === -1;
      status.textContent = ply + "手目" + (move ? "：" + move.color + " " + move.vertex : "：開始局面") + (outside ? "（図の範囲外）" : "") + (ply === origin ? "（解説の局面）" : "") + (data.incomplete && ply === data.frames.length - 1 ? "（復元記録の末尾・未終局）" : "");
      if (skipped) status.textContent += " ／ 図の範囲外の手はスキップしました";
      board.setAttribute("aria-label", status.textContent + "。マークダウン形式でコピーできます");
      previous.disabled = ply === start;
      next.disabled = ply === end;
      skipNotice.hidden = !skipped;
      skipNotice.textContent = skipped ? "図の範囲外の手はスキップしました" : "";
      seek.value = String(ply);
      seek.setAttribute("aria-valuetext", status.textContent);
      const key = marks.find(mark => Number(mark.dataset.ply) === ply);
      keyStatus.textContent = key ? key.title : "";
      marks.forEach(mark => mark.setAttribute("aria-current", Number(mark.dataset.ply) === ply ? "step" : "false"));
      const copyStatus = figure.querySelector(".go-copy-status");
      if (copyStatus) copyStatus.textContent = "";
    }
    // 全盤面のフレームを使うため、飛ばした手の捕獲結果も着地点へ反映される。
    function step(direction) {
      let ply = Number(controls.dataset.ply) + direction;
      let skipped = false;
      while (ply >= start && ply <= end && ply > 0) {
        const move = data.moves[ply - 1];
        // パスは終局確認に必要なので表示する。
        if (move.point === null || points.includes(move.point)) break;
        skipped = true;
        if ((ply === end && direction > 0) || (ply === start && direction < 0)) break;
        ply += direction;
      }
      show(ply, skipped);
    }
    previous.addEventListener("click", () => step(-1));
    next.addEventListener("click", () => step(1));
    seek.addEventListener("input", () => show(Number(seek.value)));
    marks.forEach(mark => mark.addEventListener("click", () => show(Number(mark.dataset.ply))));
    show(origin);
  });
})();

// 別々の模式図は「着手」ではなく「比較図」として切り替える。
document.querySelectorAll('.go-comparison').forEach(group => {
  const figures = Array.from(group.querySelectorAll(':scope > figure'));
  const controls = group.querySelector('.go-comparison-controls');
  if (!controls || figures.length < 2) return;
  const seek = controls.querySelector('input');
  const status = controls.querySelector('[role="status"]');
  const previous = controls.querySelector('[data-compare-step="-1"]');
  const next = controls.querySelector('[data-compare-step="1"]');
  function show(index) {
    index = Math.max(0, Math.min(figures.length - 1, index));
    figures.forEach((figure, i) => { figure.hidden = i !== index; });
    seek.value = String(index);
    status.textContent = `比較図 ${index + 1} / ${figures.length}`;
    seek.setAttribute('aria-valuetext', status.textContent);
    previous.disabled = index === 0;
    next.disabled = index === figures.length - 1;
  }
  seek.addEventListener('input', () => show(Number(seek.value)));
  previous.addEventListener('click', () => show(Number(seek.value) - 1));
  next.addEventListener('click', () => show(Number(seek.value) + 1));
  controls.hidden = false;
  show(0);
});
