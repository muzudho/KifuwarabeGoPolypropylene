// 囲碁記事の応援欄はここだけで管理します。
// enabled を false にすると、全記事の文面・リンク・挿絵をまとめて非表示にします。
const articleSupport = {
  enabled: true,
  message: 'きふわらべは「囲碁ベース」を応援しています。',
  linkText: '囲碁ベースのサイトを見る',
  href: 'https://igobase.jp/',
  image: 'assets/go-stones-cheering.png'
};

(() => {
  'use strict';
  document.getElementById('article-external-links')?.remove();
  const main = document.querySelector('main');
  if (!articleSupport.enabled || !main?.querySelector('.go-board')) return;
  const scriptUrl = document.currentScript?.src;
  const style = document.createElement('style');
  style.textContent = `
    #article-external-links { display:flex; align-items:center; gap:20px; padding:20px 24px; border:1px solid #c7d9cc; border-left:4px solid #53856a; border-radius:12px; background:#f0f6ef; margin:36px 0 12px; }
    #article-external-links .support-picture { display:block; width:120px; height:auto; flex:none; }
    #article-external-links .support-copy { min-width:0; }
    #article-external-links .support-message { font-size:1rem; font-weight:bold; margin:0 0 6px; line-height:1.8; }
    #article-external-links .support-destination { font-size:1rem; margin:0; }
    #article-external-links a { text-underline-offset:.2em; }
    @media(max-width:520px) { #article-external-links { gap:12px; padding:18px 14px; } #article-external-links .support-picture { width:80px; } }
    @media(max-width:360px) { #article-external-links { flex-direction:column; align-items:flex-start; } }
  `;
  const support = document.createElement('aside');
  support.id = 'article-external-links';
  support.setAttribute('aria-label', 'きふわらべの応援するサイト');
  support.appendChild(style);
  if (articleSupport.image && scriptUrl) {
    const illustration = document.createElement('img');
    illustration.className = 'support-picture';
    illustration.src = new URL(articleSupport.image, scriptUrl).href;
    illustration.alt = ''; // 応援の内容は隣のテキストで伝えます。
    illustration.width = 120;
    illustration.height = 60;
    illustration.loading = 'lazy';
    illustration.decoding = 'async';
    illustration.addEventListener('error', () => illustration.remove());
    support.appendChild(illustration);
  }
  const copy = document.createElement('div');
  copy.className = 'support-copy';
  const message = document.createElement('p');
  message.className = 'support-message';
  message.textContent = articleSupport.message;
  const destination = document.createElement('p');
  destination.className = 'support-destination';
  const link = document.createElement('a');
  link.textContent = articleSupport.linkText;
  link.href = articleSupport.href;
  destination.appendChild(link);
  copy.append(message, destination);
  support.appendChild(copy);
  main.appendChild(support);
})();
