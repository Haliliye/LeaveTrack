import { useState } from "react";
import { registerEmployee } from "../api/leaveRequestsApi";
import { DEPARTMENTS, ROLE_VALUES, DEFAULT_ANNUAL_DAYS } from "../departmentManagers";

/// Only reachable from HrPanel — the request carries the signed-in HR
/// user's bearer token automatically (see authHeaders() in the API
/// client), which is what lets the backend allow a privileged-role
/// registration after the system's first (bootstrap) account.
export default function CreateStaffForm() {
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [role, setRole] = useState("Manager");
  const [department, setDepartment] = useState(DEPARTMENTS[0]);
  const [status, setStatus] = useState({ state: "idle", message: "" });

  async function handleSubmit(e) {
    e.preventDefault();
    setStatus({ state: "submitting", message: "" });
    try {
      await registerEmployee({
        fullName,
        email,
        password,
        department,
        managerId: null,
        annualLeaveDays: DEFAULT_ANNUAL_DAYS,
        role: ROLE_VALUES[role],
      });
      setStatus({ state: "success", message: `${role} account created for ${fullName}.` });
      setFullName("");
      setEmail("");
      setPassword("");
    } catch (err) {
      setStatus({ state: "error", message: err.message });
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="field-row">
        <div className="field">
          <label htmlFor="staffRole">Role</label>
          <select id="staffRole" value={role} onChange={(e) => setRole(e.target.value)}>
            <option value="Manager">Manager</option>
            <option value="Hr">HR</option>
          </select>
        </div>
        <div className="field">
          <label htmlFor="staffDept">Department</label>
          <select id="staffDept" value={department} onChange={(e) => setDepartment(e.target.value)}>
            {DEPARTMENTS.map((d) => (
              <option key={d} value={d}>{d}</option>
            ))}
          </select>
        </div>
      </div>

      <div className="field">
        <label htmlFor="staffName">Full name</label>
        <input id="staffName" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
      </div>

      <div className="field-row">
        <div className="field">
          <label htmlFor="staffEmail">Email</label>
          <input id="staffEmail" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="staffPassword">Temp password</label>
          <input
            id="staffPassword"
            type="password"
            minLength={8}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
          />
        </div>
      </div>

      <button type="submit" className="btn btn-ghost btn-block" disabled={status.state === "submitting"}>
        {status.state === "submitting" ? "Creating…" : "Create staff account"}
      </button>

      {status.state === "success" && <p className="status-line status-success">{status.message}</p>}
      {status.state === "error" && <p className="status-line status-error">{status.message}</p>}
    </form>
  );
}
