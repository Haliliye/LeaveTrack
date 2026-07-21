import { useState } from "react";
import LoginScreen from "./components/LoginScreen";
import EmployeePanel from "./components/EmployeePanel";
import ManagerPanel from "./components/ManagerPanel";
import HrPanel from "./components/HrPanel";
import NotificationBell from "./components/NotificationBell";
import { logout as clearToken } from "./api/leaveRequestsApi";

const SESSION_STORAGE_KEY = "leavetrack_session";

function loadStoredSession() {
  try {
    const raw = localStorage.getItem(SESSION_STORAGE_KEY);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export default function App() {
  const [session, setSession] = useState(loadStoredSession);

  function handleLoggedIn(result) {
    // result: { token, employeeId, fullName, role, department } — the
    // token itself is already stashed by api/leaveRequestsApi's login();
    // this is just the rest of the session for display/routing.
    const nextSession = {
      employeeId: result.employeeId,
      fullName: result.fullName,
      role: result.role, // "Employee" | "Manager" | "Hr"
      department: result.department,
    };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(nextSession));
    setSession(nextSession);
  }

  function handleLogOut() {
    clearToken();
    localStorage.removeItem(SESSION_STORAGE_KEY);
    setSession(null);
  }

  if (!session) {
    return <LoginScreen onLoggedIn={handleLoggedIn} />;
  }

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="masthead">
          <h1>LeaveTrack</h1>
          <span className="tagline">requisition &amp; approval register — form LT-100</span>
        </div>
        <div className="header-right">
          <NotificationBell />
          <div className="form-number">
            REV. 2026-07
            <br />
            CQRS / DDD ED.
          </div>
        </div>
      </header>

      {session.role === "Employee" && <EmployeePanel session={session} onLogOut={handleLogOut} />}
      {session.role === "Manager" && <ManagerPanel session={session} onLogOut={handleLogOut} />}
      {session.role === "Hr" && <HrPanel session={session} onLogOut={handleLogOut} />}
    </div>
  );
}
