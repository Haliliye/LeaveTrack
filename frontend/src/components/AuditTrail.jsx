import { useState, useEffect } from "react";
import { getAuditTrail } from "../api/leaveRequestsApi";

const EVENT_LABELS = {
  Requested: "Filed",
  ApprovedByManager: "Approved by manager",
  ApprovedByHr: "Approved by HR",
  Rejected: "Rejected",
  Cancelled: "Cancelled",
};

function formatDateTime(iso) {
  return new Date(iso).toLocaleString(undefined, { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
}

export default function AuditTrail({ leaveRequestId }) {
  const [entries, setEntries] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    getAuditTrail(leaveRequestId)
      .then(setEntries)
      .catch((err) => setError(err.message));
  }, [leaveRequestId]);

  if (error) return <p className="status-line status-error" style={{ marginTop: 6 }}>{error}</p>;
  if (!entries) return <p className="hint" style={{ marginTop: 6 }}>Loading history…</p>;

  return (
    <ul style={{ margin: "8px 0 0", paddingLeft: 16, fontFamily: "var(--font-mono)", fontSize: 12, color: "var(--ink-muted)" }}>
      {entries.map((e, i) => (
        <li key={i}>
          {formatDateTime(e.occurredAtUtc)} — {EVENT_LABELS[e.eventType] ?? e.eventType}
          {e.details ? ` (${e.details})` : ""}
        </li>
      ))}
    </ul>
  );
}
