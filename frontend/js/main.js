import { fetchJobs, runCrawler } from './api.js';
import { renderJobs, renderStats } from './jobs.js';
import { state } from './state.js';
import { openModal, closeModal } from './modal.js';
import { clearCrawlerStatus, showCrawlerStatus, showToast } from './ui.js';

function attachFilterEvents() {
  document.querySelectorAll('.chip').forEach(chip => {
    chip.addEventListener('click', () => {
      const { filter, value } = chip.dataset;
      chip.closest('.filter-chips').querySelectorAll('.chip').forEach(item => item.classList.remove('active'));
      chip.classList.add('active');
      state.filters[filter] = value;
      refreshJobs();
    });
  });

  document.getElementById('searchInput').addEventListener('input', refreshJobs);

  document.getElementById('sortSelect').addEventListener('change', event => {
    state.sort = event.target.value;
    refreshJobs();
  });

  document.querySelectorAll('[data-nav]').forEach(button => {
    button.addEventListener('click', () => {
      document.querySelectorAll('[data-nav]').forEach(item => item.classList.remove('active'));
      button.classList.add('active');
      state.showSaved = button.dataset.nav === 'salvas';
      refreshJobs();
    });
  });
}

function attachModalEvents() {
  document.getElementById('closeModalBtn').addEventListener('click', closeModal);

  document.getElementById('modalOverlay').addEventListener('click', event => {
    if (event.target.id === 'modalOverlay') {
      closeModal();
    }
  });

  document.addEventListener('keydown', event => {
    if (event.key === 'Escape') {
      closeModal();
    }
  });
}

function attachCrawlerEvent() {
  document.getElementById('crawlerBtn').addEventListener('click', async () => {
    const button = document.getElementById('crawlerBtn');
    const originalLabel = button.textContent;

    button.disabled = true;
    button.textContent = 'Buscando vagas...';
    showCrawlerStatus('loading', 'Atualizando vagas', 'Executando o crawler no backend e sincronizando novas oportunidades.');

    try {
      const result = await runCrawler();

      const totalNewJobs =
        typeof result === 'number'
          ? result
          : result?.newJobs ?? result?.count ?? 0;

      showCrawlerStatus('success', 'Atualizacao concluida', `${totalNewJobs} nova(s) vaga(s) adicionada(s) com sucesso.`);
      showToast('Crawler executado com sucesso.', 'success');
      await loadJobs();
    } catch (error) {
      console.error(error);
      showCrawlerStatus('error', 'Nao foi possivel atualizar agora', 'A fonte ou a API falhou temporariamente. Tente novamente em instantes.');
      showToast('Erro ao executar o crawler.', 'error');
    } finally {
      button.disabled = false;
      button.textContent = originalLabel;

      setTimeout(() => {
        clearCrawlerStatus();
      }, 2500);
    }
  });
}

function toggleSave(jobId) {
  const id = String(jobId);

  if (state.savedJobs.has(id)) {
    state.savedJobs.delete(id);
    showToast('Vaga removida dos salvos.', 'success');
  } else {
    state.savedJobs.add(id);
    showToast('Vaga salva com sucesso.', 'success');
  }

  localStorage.setItem('savedJobs', JSON.stringify([...state.savedJobs]));
  refreshJobs();
}

function refreshJobs() {
  renderJobs(openModal, toggleSave);
  renderStats();
}

async function loadJobs() {
  try {
    state.allJobs = await fetchJobs();
    refreshJobs();
  } catch (error) {
    console.error(error);
    showToast('Nao foi possivel carregar as vagas da API.', 'error');
  }
}

attachFilterEvents();
attachModalEvents();
attachCrawlerEvent();
loadJobs();
