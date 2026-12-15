/** Đặt lối tắt cạnh nút đóng của hộp chi tiết Kho bài khi trang đó dùng renderer chung. */
export function mountCatalogArtLink(): void {
  if (typeof document === 'undefined' || (import.meta.env?.PROD && import.meta.env.MODE !== 'authoring-local')) return;
  const detail = document.querySelector('dialog.cat-detail#detail');
  const slot = detail?.querySelector('#d-card'), actions = detail?.querySelector('.d-actions');
  if (!slot || !actions) return;

  const link = document.createElement('a');
  link.className = 'btn mc-catalog-art-link';
  link.textContent = 'Căn chỉnh ảnh';
  link.hidden = true;
  actions.prepend(link);

  new MutationObserver(() => {
    const id = slot.querySelector<HTMLElement>(':scope > .mc')?.dataset.id;
    link.hidden = !id;
    if (!id) return;
    const url = new URL('./images-review.html', location.href);
    url.searchParams.set('card', id);
    link.href = url.href;
  }).observe(slot, { childList: true });
}
