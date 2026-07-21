import { useState, useEffect } from "react";
import { getEmployees, adjustEntitlement } from "../api/leaveRequestsApi";

export default function EmployeeDirectory() {
  const [employees, setEmployees] = useState(null);
  const [error, setError] = useState("");
  const [editingId, setEditingId] = useState(null);
  const [draftDays, setDraftDays] = useState("");
  const [savingId, setSavingId] = useState(null);

  async function load() {
    try {
      const result = await getEmployees();
      setEmployees(result);
    } catch (err) {
      setError(err.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  function startEdit(emp) {
    setEditingId(emp.id);
    setDraftDays(String(emp.totalAnnualDays));
  }

  async function save(emp) {
    setSavingId(emp.id);
    setError("");
    try {
      await adjustEntitlement({ employeeId: emp.id, totalAnnualDays: Number(draftDays) });
      setEditingId(null);
      await load();
    } catch (err) {
      setError(err.message);
    } finally {
      setSavingId(null);
    }
  }

  if (error) return <p className="status-line status-error">{error}</p>;
  if (!employees) return <div className="empty-state">Loading…</div>;

  return (
    <div className="approval-list">
      {employees.map((emp) => (
        <div key={emp.id} className="directory-row">
          <div className="info">
            <span className="name-line">{emp.fullName}</span>{" "}
            <span className="dept">{emp.department} · {emp.role}</span>
            <div className="meta">
              {editingId === emp.id ? (
                <>
                  entitlement:{" "}
                  <input
                    type="number"
                    min="0"
                    value={draftDays}
                    onChange={(e) => setDraftDays(e.target.value)}
                    className="entitlement-input"
                  />{" "}
                  days · {emp.usedDays} used
                </>
              ) : (
                <>{emp.remainingDays} remaining / {emp.totalAnnualDays} total · {emp.usedDays} used</>
              )}
            </div>
          </div>
          {editingId === emp.id ? (
            <div className="card-actions">
              <button className="btn btn-primary btn-sm" disabled={savingId === emp.id} onClick={() => save(emp)}>
                Save
              </button>
              <button className="btn btn-ghost btn-sm" onClick={() => setEditingId(null)}>
                Cancel
              </button>
            </div>
          ) : (
            <button className="btn btn-ghost btn-sm" onClick={() => startEdit(emp)}>
              Adjust
            </button>
          )}
        </div>
      ))}
    </div>
  );
}
