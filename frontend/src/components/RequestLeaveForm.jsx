import { useState } from "react";
import { requestLeave } from "../api/leaveRequestsApi";

const LEAVE_TYPES = [
  { value: 0, label: "Annual" },
  { value: 1, label: "Sick" },
  { value: 2, label: "Unpaid" },
  { value: 3, label: "Bereavement" },
];

export default function RequestLeaveForm({ onSubmitted }) {
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const [type, setType] = useState(0);
  const [status, setStatus] = useState({ state: "idle", message: "" });

  async function handleSubmit(e) {
    e.preventDefault();
    setStatus({ state: "submitting", message: "" });

    try {
      // No employeeId here — the server reads it from the bearer token.
      const result = await requestLeave({ startDate, endDate, type });
      setStatus({ state: "success", message: `Request submitted — id ${result.id.slice(0, 8)}…` });
      setStartDate("");
      setEndDate("");
      onSubmitted?.(result.id);
    } catch (err) {
      // Domain invariant violations (insufficient balance, overlapping dates)
      // and validation errors both surface here as readable messages.
      setStatus({ state: "error", message: err.message });
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="field-row">
        <div className="field">
          <label htmlFor="startDate">Start date</label>
          <input
            id="startDate"
            type="date"
            value={startDate}
            onChange={(e) => setStartDate(e.target.value)}
            required
          />
        </div>
        <div className="field">
          <label htmlFor="endDate">End date</label>
          <input
            id="endDate"
            type="date"
            value={endDate}
            onChange={(e) => setEndDate(e.target.value)}
            required
          />
        </div>
      </div>

      <div className="field">
        <label htmlFor="type">Leave type</label>
        <select id="type" value={type} onChange={(e) => setType(Number(e.target.value))}>
          {LEAVE_TYPES.map((t) => (
            <option key={t.value} value={t.value}>{t.label}</option>
          ))}
        </select>
      </div>

      <button type="submit" className="btn btn-primary btn-block" disabled={status.state === "submitting"}>
        {status.state === "submitting" ? "Submitting…" : "Submit request"}
      </button>

      {status.state === "success" && <p className="status-line status-success">{status.message}</p>}
      {status.state === "error" && <p className="status-line status-error">{status.message}</p>}
    </form>
  );
}
