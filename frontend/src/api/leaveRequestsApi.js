// Reads from .env.local (VITE_API_URL) if present, otherwise falls back to
// the default dev port. IMPORTANT: Vite only reads .env.local at startup —
// if you create or edit it while `npm run dev` is already running, stop
// the server (Ctrl+C) and restart it, or the new value won't take effect.
const BASE_URL = import.meta.env.VITE_API_URL || "https://localhost:54138/api";

const TOKEN_STORAGE_KEY = "leavetrack_token";

export function getToken() {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function setToken(token) {
  if (token) localStorage.setItem(TOKEN_STORAGE_KEY, token);
  else localStorage.removeItem(TOKEN_STORAGE_KEY);
}

async function handle(response, fallbackMessage) {
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new Error(body.error || body.errors?.[0] || fallbackMessage);
  }
  if (response.status === 204) return null;
  return response.json();
}

function authHeaders() {
  const token = getToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

export async function getMyNotifications() {
  const response = await fetch(`${BASE_URL}/notifications`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load notifications.");
}

export async function markNotificationRead(notificationId) {
  const response = await fetch(`${BASE_URL}/notifications/${notificationId}/read`, {
    method: "POST",
    headers: { ...authHeaders() },
  });
  return handle(response, "Failed to mark notification read.");
}

// ---- Auth ----

export async function login({ email, password }) {
  const response = await fetch(`${BASE_URL}/auth/login`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, password }),
  });
  const result = await handle(response, "Login failed.");
  setToken(result.token);
  return result; // { token, employeeId, fullName, role, department }
}

export function logout() {
  setToken(null);
}

// ---- Employees / registration ----

export async function registerEmployee({ fullName, email, password, department, managerId, annualLeaveDays, role }) {
  const response = await fetch(`${BASE_URL}/employees`, {
    method: "POST",
    // authHeaders() attaches a bearer token only if one exists in
    // localStorage — harmless for public self-registration (no token yet),
    // and necessary for an HR user creating a Manager/HR staff account.
    headers: { "Content-Type": "application/json", ...authHeaders() },
    body: JSON.stringify({
      fullName,
      email,
      password,
      department,
      managerId: managerId || null,
      annualLeaveDays,
      role, // 0 = Employee, 1 = Manager, 2 = Hr
    }),
  });
  return handle(response, "Registration failed.");
}

export async function getManagersByDepartment(department) {
  const params = new URLSearchParams({ department });
  const response = await fetch(`${BASE_URL}/employees/managers?${params}`);
  return handle(response, "Could not load managers.");
}

export async function getEmployees() {
  const response = await fetch(`${BASE_URL}/employees`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load employee directory.");
}

export async function adjustEntitlement({ employeeId, totalAnnualDays }) {
  const response = await fetch(`${BASE_URL}/employees/${employeeId}/entitlement`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json", ...authHeaders() },
    body: JSON.stringify({ totalAnnualDays }),
  });
  return handle(response, "Failed to adjust entitlement.");
}

// ---- Leave requests (command side) — no ids in the body, the server
// derives "who" entirely from the bearer token. ----

export async function requestLeave({ startDate, endDate, type }) {
  const response = await fetch(`${BASE_URL}/leave-requests`, {
    method: "POST",
    headers: { "Content-Type": "application/json", ...authHeaders() },
    body: JSON.stringify({ startDate, endDate, type }),
  });
  return handle(response, "Leave request failed.");
}

export async function approveByManager({ leaveRequestId }) {
  const response = await fetch(`${BASE_URL}/leave-requests/${leaveRequestId}/approve-by-manager`, {
    method: "POST",
    headers: { ...authHeaders() },
  });
  return handle(response, "Could not approve as manager.");
}

export async function approveByHr({ leaveRequestId }) {
  const response = await fetch(`${BASE_URL}/leave-requests/${leaveRequestId}/approve-by-hr`, {
    method: "POST",
    headers: { ...authHeaders() },
  });
  return handle(response, "Could not approve as HR.");
}

export async function rejectLeaveRequest({ leaveRequestId, reason }) {
  const response = await fetch(`${BASE_URL}/leave-requests/${leaveRequestId}/reject`, {
    method: "POST",
    headers: { "Content-Type": "application/json", ...authHeaders() },
    body: JSON.stringify({ reason }),
  });
  return handle(response, "Could not reject request.");
}

export async function cancelLeaveRequest({ leaveRequestId }) {
  const response = await fetch(`${BASE_URL}/leave-requests/${leaveRequestId}/cancel`, {
    method: "POST",
    headers: { ...authHeaders() },
  });
  return handle(response, "Could not cancel request.");
}

export async function getTeamCalendar(department) {
  const params = new URLSearchParams({ department });
  const response = await fetch(`${BASE_URL}/leave-requests/team-calendar?${params}`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load team calendar.");
}

export async function getMyLeaveHistory() {
  const response = await fetch(`${BASE_URL}/leave-requests/mine`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load your leave history.");
}

export async function getAuditTrail(leaveRequestId) {
  const response = await fetch(`${BASE_URL}/leave-requests/${leaveRequestId}/audit`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load history.");
}

// ---- Leave requests (query side) ----

export async function getPendingForManager(page = 1, pageSize = 50) {
  const params = new URLSearchParams({ page, pageSize });
  const response = await fetch(`${BASE_URL}/leave-requests/pending/manager?${params}`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load pending approvals.");
}

export async function getPendingForHr(page = 1, pageSize = 50) {
  const params = new URLSearchParams({ page, pageSize });
  const response = await fetch(`${BASE_URL}/leave-requests/pending/hr?${params}`, { headers: { ...authHeaders() } });
  return handle(response, "Failed to load pending approvals.");
}
