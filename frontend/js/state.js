export const API_URL = 'http://localhost:5000/api';

export const state = {
  allJobs: [],
  filters: {
    area: 'todas',
    mod: 'todas',
    estado: 'todas'
  },
  sort: 'recent',
  showSaved: false,
  savedJobs: new Set(JSON.parse(localStorage.getItem('savedJobs') || '[]')),
  currentJob: null
};