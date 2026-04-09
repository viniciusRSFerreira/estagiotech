import { state } from './state.js';

const AREA_LABELS = {
  dev: 'Dev',
  dados: 'Dados',
  infra: 'Infra/Cloud',
  ia: 'IA/ML',
  produto: 'Produto'
};

const MODE_LABELS = {
  remoto: 'Remoto',
  hibrido: 'Híbrido',
  presencial: 'Presencial'
};

export function getFilteredJobs() {
  const query = document.getElementById('searchInput').value.trim().toLowerCase();
  let jobs = [...state.allJobs];

  if (query) {
    jobs = jobs.filter(job =>
      job.title.toLowerCase().includes(query) ||
      job.company.toLowerCase().includes(query) ||
      job.city.toLowerCase().includes(query) ||
      job.state.toLowerCase().includes(query) ||
      job.stack.some(item => item.toLowerCase().includes(query))
    );
  }

  if (state.filters.area !== 'todas') {
    jobs = jobs.filter(job => job.area === state.filters.area);
  }

  if (state.filters.mod !== 'todas') {
    jobs = jobs.filter(job => job.mode === state.filters.mod);
  }

  if (state.filters.estado !== 'todas') {
    jobs = jobs.filter(job => job.state === state.filters.estado);
  }

  if (state.showSaved) {
    jobs = jobs.filter(job => state.savedJobs.has(String(job.id)));
  }

  if (state.sort === 'salary') {
    jobs.sort((a, b) => b.salary - a.salary);
  } else if (state.sort === 'company') {
    jobs.sort((a, b) => a.company.localeCompare(b.company));
  } else {
    jobs.sort((a, b) => new Date(b.publishedAt) - new Date(a.publishedAt));
  }

  return jobs;
}

export function renderStats() {
  document.getElementById('totalJobs').textContent = state.allJobs.length;
  document.getElementById('totalCompanies').textContent = new Set(state.allJobs.map(job => job.company)).size;
  document.getElementById('newToday').textContent = state.allJobs.filter(job => isToday(job.publishedAt)).length;

  const avg = state.allJobs.length
    ? Math.round(state.allJobs.reduce((sum, job) => sum + job.salary, 0) / state.allJobs.length)
    : 0;

  document.getElementById('avgSalary').textContent = `R$${(avg / 1000).toFixed(1)}k`;
}

export function renderJobs(onOpenModal, onToggleSave) {
  const jobs = getFilteredJobs();
  const jobsGrid = document.getElementById('jobsGrid');
  const emptyState = document.getElementById('emptyState');
  document.getElementById('visibleCount').textContent = jobs.length;

  if (jobs.length === 0) {
    jobsGrid.innerHTML = '';
    emptyState.innerHTML = `
      <div class="empty-icon">[]</div>
      <div class="empty-title">Nenhuma vaga encontrada por aqui</div>
      <div class="empty-sub">Ajuste os filtros, refine a busca ou rode o crawler para trazer novas oportunidades.</div>
    `;
    emptyState.classList.add('show');
    return;
  }

  emptyState.classList.remove('show');

  jobsGrid.innerHTML = jobs.map(job => {
    const isSaved = state.savedJobs.has(String(job.id));
    const logoStyles = `background:${job.logoColor}22;color:${job.logoColor};border:1px solid ${job.logoColor}44`;
    const company = job.company || 'Empresa não informada';
    const location = buildLocation(job.city, job.state);

    return `
      <article class="job-card" data-job-id="${job.id}">
        <div class="job-card-top">
          <div class="job-company-info">
            <div class="company-logo" style="${logoStyles}">${job.logo}</div>
            <div class="job-main">
              <div class="job-title">${job.title}</div>
              <div class="job-company-row">
                <div class="job-company">${company}</div>
                ${location ? `<div class="job-location">${location}</div>` : ''}
              </div>
              <div class="job-tags">
                <span class="tag tag-area">${AREA_LABELS[job.area] ?? job.area}</span>
                <span class="tag tag-mode">${MODE_LABELS[job.mode] ?? job.mode}</span>
                ${job.stack.slice(0, 3).map(item => `<span class="tag tag-stack">${item}</span>`).join('')}
              </div>
            </div>
          </div>
          <div class="job-right">
            <button class="job-save-btn ${isSaved ? 'saved' : ''}" data-save-id="${job.id}">
              ${isSaved ? '★' : '☆'}
            </button>
          </div>
        </div>
        <div class="job-card-bottom">
          <div class="job-bottom-meta">
            <div class="job-meta job-salary ${job.salary > 0 ? '' : 'job-meta-muted'}">${formatSalary(job.salary)}</div>
            <div class="job-meta">${MODE_LABELS[job.mode] ?? job.mode}</div>
            <div class="job-meta">${formatDate(job.publishedAt)}</div>
          </div>
          <button class="apply-btn" data-apply-id="${job.id}">Ver vaga</button>
        </div>
      </article>
    `;
  }).join('');

  document.querySelectorAll('[data-apply-id]').forEach(button => {
    button.addEventListener('click', event => {
      event.stopPropagation();

      const jobId = Number(button.dataset.applyId);
      const job = state.allJobs.find(item => item.id === jobId);

      if (job?.url) {
        window.open(job.url, '_blank');
      }
    });
  });

  document.querySelectorAll('[data-save-id]').forEach(button => {
    button.addEventListener('click', event => {
      event.stopPropagation();
      onToggleSave(Number(button.dataset.saveId));
    });
  });

  document.querySelectorAll('[data-job-id]').forEach(card => {
    card.addEventListener('click', () => onOpenModal(Number(card.dataset.jobId)));
  });
}

function formatDate(value) {
  const date = new Date(value);
  return date.toLocaleDateString('pt-BR');
}

function isToday(value) {
  const today = new Date();
  const date = new Date(value);
  return today.toDateString() === date.toDateString();
}

function formatSalary(salary) {
  return salary > 0 ? `R$ ${salary.toLocaleString('pt-BR')}/mês` : 'Bolsa não informada';
}

function buildLocation(city, state) {
  const cleanState = !state || state === 'N/A' ? '' : state;
  return [city, cleanState].filter(Boolean).join(', ');
}
