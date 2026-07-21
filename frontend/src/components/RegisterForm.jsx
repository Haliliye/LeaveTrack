import { useState, useEffect } from "react";
import { registerEmployee, getManagersByDepartment, login } from "../api/leaveRequestsApi";
import { DEPARTMENTS, ROLE_VALUES, DEFAULT_ANNUAL_DAYS } from "../departmentManagers";

export default function RegisterForm({ onLoggedIn }) {
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [role, setRole] = useState("Employee");
  const [department, setDepartment] = useState(DEPARTMENTS[0]);
  const [managerId, setManagerId] = useState("");
  const [managers, setManagers] = useState([]);
  const [status, setStatus] = useState({ state: "idle", message: "" });

  // Only an Employee needs a manager on file — Managers and HR don't report
  // to a department manager in this model.
  useEffect(() => {
    if (role !== "Employee") return;
    getManagersByDepartment(department)
      .then((list) => {
        setManagers(list);
        setManagerId(list[0]?.id ?? "");
      })
      .catch(() => setManagers([]));
  }, [department, role]);

  async function handleSubmit(e) {
    e.preventDefault();
    setStatus({ state: "submitting", message: "" });

    try {
      await registerEmployee({
        fullName,
        email,
        password,
        department,
        managerId: role === "Employee" ? managerId : null,
        annualLeaveDays: DEFAULT_ANNUAL_DAYS,
        role: ROLE_VALUES[role],
      });

      // Registration doesn't log you in by itself — do that immediately
      // after, so "create an account" reads as one action, not two.
      const session = await login({ email, password });
      onLoggedIn(session);
    } catch (err) {
      setStatus({ state: "error", message: err.message });
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="field">
        <label htmlFor="role">I am a…</label>
        <select id="role" value={role} onChange={(e) => setRole(e.target.value)}>
          <option value="Employee">Employee</option>
          <option value="Manager">Manager</option>
          <option value="Hr">HR</option>
        </select>
      </div>

      <div className="field">
        <label htmlFor="fullName">Full name</label>
        <input id="fullName" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
      </div>

      <div className="field-row">
        <div className="field">
          <label htmlFor="email">Email</label>
          <input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            minLength={8}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
          />
        </div>
      </div>

      <div className="field">
        <label htmlFor="department">Department</label>
        <select id="department" value={department} onChange={(e) => setDepartment(e.target.value)}>
          {DEPARTMENTS.map((d) => (
            <option key={d} value={d}>{d}</option>
          ))}
        </select>
      </div>

      {role === "Employee" && (
        <div className="field">
          <label htmlFor="managerId">Manager</label>
          {managers.length > 0 ? (
            <select id="managerId" value={managerId} onChange={(e) => setManagerId(e.target.value)}>
              {managers.map((m) => (
                <option key={m.id} value={m.id}>{m.fullName}</option>
              ))}
            </select>
          ) : (
            <p className="hint" style={{ marginTop: 0 }}>
              No manager registered for {department} yet — register one first (choose "Manager" above).
            </p>
          )}
        </div>
      )}

      <button
        type="submit"
        className="btn btn-primary btn-block"
        disabled={status.state === "submitting" || (role === "Employee" && managers.length === 0)}
      >
        {status.state === "submitting" ? "Creating account…" : "Create account & sign in"}
      </button>

      {status.state === "error" && <p className="status-line status-error">{status.message}</p>}

      <p className="hint">
        Starts with {DEFAULT_ANNUAL_DAYS} annual days — HR can adjust this later from the Employee Directory.
      </p>

      {role !== "Employee" && (
        <p className="hint">
          Manager/HR self-registration only works for the very first account in a fresh system.
          After that, an existing HR user has to create new staff accounts from their panel.
        </p>
      )}
    </form>
  );
}
