import { API_URL } from './state.js';

export async function fetchJobs() {
  const response = await fetch(`${API_URL}/jobs`);

  if (!response.ok) {
    throw new Error('Não foi possível carregar as vagas.');
  }

  return await response.json();
}

export async function runCrawler() {
  const response = await fetch(`${API_URL}/crawler/run`, {
    method: 'POST'
  });

  if (!response.ok) {
    throw new Error('Não foi possível executar o crawler.');
  }

  return await response.json();
}