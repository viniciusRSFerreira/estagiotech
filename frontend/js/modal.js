import { state } from './state.js';

const MODE_LABELS = {
  remoto: 'Remoto',
  hibrido: 'Híbrido',
  presencial: 'Presencial'
};

export function openModal(jobId) {
  const job = state.allJobs.find(item => item.id === jobId);
  if (!job) return;

  state.currentJob = job;

  const companyLine = buildCompanyLine(job.company, job.city, job.state);
  const description = getDescription(job);
  const requirements = Array.isArray(job.requirements) ? job.requirements.filter(Boolean) : [];
  const stack = Array.isArray(job.stack) ? job.stack.filter(Boolean) : [];

  document.getElementById('modalTitle').textContent = job.title;
  document.getElementById('modalCompany').textContent = companyLine;
  document.getElementById('modalDesc').textContent = description;

  document.getElementById('modalReqs').innerHTML = requirements.length > 0
    ? requirements.map(item => `<li>${item}</li>`).join('')
    : `<li class="modal-empty-item">Não informado</li>`;

  document.getElementById('modalStack').innerHTML = stack.length > 0
    ? stack.map(item => `<span class="tag tag-stack">${item}</span>`).join('')
    : `<span class="tag tag-empty">Não informado</span>`;

  document.getElementById('modalMeta').innerHTML = `
    <div class="modal-meta-item">
      <div class="modal-meta-key">Bolsa</div>
      <div class="modal-meta-val">${formatSalary(job.salary)}</div>
    </div>
    <div class="modal-meta-item">
      <div class="modal-meta-key">Modalidade</div>
      <div class="modal-meta-val">${MODE_LABELS[job.mode] ?? job.mode ?? 'Não informado'}</div>
    </div>
    <div class="modal-meta-item">
      <div class="modal-meta-key">Fonte</div>
      <div class="modal-meta-val">${job.source || 'Não informado'}</div>
    </div>
    <div class="modal-meta-item">
      <div class="modal-meta-key">Publicada em</div>
      <div class="modal-meta-val">${new Date(job.publishedAt).toLocaleDateString('pt-BR')}</div>
    </div>
  `;

  document.getElementById('modalApply').onclick = () => {
    if (job.url) {
      window.open(job.url, '_blank');
    }
  };

  document.getElementById('modalOverlay').classList.add('show');
}

export function closeModal() {
  document.getElementById('modalOverlay').classList.remove('show');
}

function buildCompanyLine(company, city, state) {
  const location = buildLocation(city, state);
  return [company || 'Empresa não informada', location].filter(Boolean).join(' · ');
}

function buildLocation(city, state) {
  const cleanState = !state || state === 'N/A' ? '' : state;
  return [city, cleanState].filter(Boolean).join(', ');
}

function getDescription(job) {
  if (job.description && job.description.trim()) {
    return job.description.trim();
  }

  const location = buildLocation(job.city, job.state);
  return [job.title, location].filter(Boolean).join(' · ') || 'Não informado';
}

function formatSalary(salary) {
  return salary > 0 ? `R$ ${salary.toLocaleString('pt-BR')}` : 'Bolsa não informada';
}
