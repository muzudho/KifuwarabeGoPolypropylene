// 各記事末尾の外部リンク。ここだけ編集すれば全記事へ反映される。
// 全て非表示にするときは [] にする。リンク先へはクリック時だけ移動する。
const articleExternalLinks = [
  { text: "［別サイト］きふわらべは囲碁ベースを応援します。", href: "https://igobase.jp" }
];

(() => {
  "use strict";
  // 一覧ページには付けず、盤図のある記事だけを対象にする。
  const main = document.querySelector("main");
  if (!main || !main.querySelector(".go-board")) return;
  document.getElementById("article-external-links")?.remove();
  if (!articleExternalLinks.length) return;
  const links = document.createElement("aside");
  links.id = "article-external-links";
  links.setAttribute("aria-label", "関連する外部サイト");
  articleExternalLinks.forEach(item => {
    const paragraph = document.createElement("p");
    const anchor = document.createElement("a");
    anchor.textContent = item.text;
    anchor.href = item.href;
    paragraph.appendChild(anchor);
    links.appendChild(paragraph);
  });
  main.appendChild(links);
})();
