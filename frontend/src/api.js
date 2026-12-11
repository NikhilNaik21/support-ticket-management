// All HTTP calls live here. Pages never call fetch() directly.

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5097/api';
const STORAGE_KEY = 'ticket-auth';

// ---------- stored auth state (token + user) ----------
export function getAuth() {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY));
  } catch {
    return null;
  }
}
export function saveAuth(auth) {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(auth));
}
export function clearAuth() {
  localStorage.removeItem(STORAGE_KEY);
}

// ---------- error type ----------
export class ApiError extends Error {
  constructor(message, status, errors) {
    super(message);
    this.status = status;
    this.errors = errors; // validation errors: { Field: ["message", ...] }
  }
}

// Turns an ApiError into a flat list of messages to show on screen.
export function errorMessages(err) {
  if (err?.errors) return Object.values(err.errors).flat();
  return [err?.message || 'Something went wrong.'];
}

// ---------- core request helper ----------
async function request(path, { method = 'GET', body } = {}) {
  const auth = getAuth();
  const headers = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (auth?.token) headers.Authorization = `Bearer ${auth.token}`;

  let res;
  try {
    res = await fetch(`${API_URL}${path}`, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
  } catch {
    throw new ApiError('Cannot reach the server. Is the API running?', 0);
  }

  const text = await res.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = null;
    }
  }

  if (!res.ok) {
    // Token expired / invalid while logged in -> clear it and go to login.
    if (res.status === 401 && auth?.token) {
      clearAuth();
      window.location.assign('/login');
    }
    throw new ApiError(data?.message || `Request failed (${res.status})`, res.status, data?.errors);
  }
  return data;
}

// ---------- endpoints ----------
export const authApi = {
  register: (name, email, password) => request('/auth/register', { method: 'POST', body: { name, email, password } }),
  login: (email, password) => request('/auth/login', { method: 'POST', body: { email, password } }),
};

export const ticketApi = {
  // admin => all tickets, normal user => only their own
  list: (isAdmin, { status, pageNumber, pageSize }) => {
    const params = new URLSearchParams({ pageNumber, pageSize });
    if (status) params.set('status', status);
    return request(`${isAdmin ? '/tickets' : '/tickets/my'}?${params}`);
  },
  get: (id) => request(`/tickets/${id}`),
  create: (title, description) => request('/tickets', { method: 'POST', body: { title, description } }),
  update: (id, title, description) => request(`/tickets/${id}`, { method: 'PUT', body: { title, description } }),
  setStatus: (id, status) => request(`/tickets/${id}/status`, { method: 'PATCH', body: { status } }),
};
