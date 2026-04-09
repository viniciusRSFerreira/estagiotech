let toastTimer;

export function showToast(message, type = 'success') {
  const toast = document.getElementById('toast');
  if (!toast) return;

  toast.textContent = message;
  toast.classList.remove('success', 'error');
  toast.classList.add(type);
  toast.classList.add('show');

  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => {
    toast.classList.remove('show');
    toast.classList.remove('success', 'error');
  }, 2800);
}

export function showCrawlerStatus(type, title, message) {
  const status = document.getElementById('crawlerStatus');
  if (!status) return;

  status.className = `crawler-status show ${type}`;
  status.innerHTML = `
    <div class="crawler-status-icon" aria-hidden="true"></div>
    <div class="crawler-status-body">
      <div class="crawler-status-title">${title}</div>
      <div class="crawler-status-text">${message}</div>
    </div>
  `;
}

export function clearCrawlerStatus() {
  const status = document.getElementById('crawlerStatus');
  if (!status) return;

  status.className = 'crawler-status';
  status.innerHTML = '';
}
