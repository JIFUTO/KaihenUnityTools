// リスティングページの「VCCに追加」「URLをコピー」ボタン
const LISTING_URL = "{{ listingInfo.Url }}";

document.getElementById('addToVcc').addEventListener('click', () => {
  window.location.assign('vcc://vpm/addRepo?url=' + encodeURIComponent(LISTING_URL));
});

document.getElementById('copyUrl').addEventListener('click', async (e) => {
  try {
    await navigator.clipboard.writeText(LISTING_URL);
    e.target.textContent = 'コピーしました';
  } catch {
    document.getElementById('listingUrl').select();
  }
  setTimeout(() => { e.target.textContent = 'URLをコピー'; }, 1500);
});
