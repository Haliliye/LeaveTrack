import { useState, useEffect } from "react";
import { getTeamCalendar } from "../api/leaveRequestsApi";

function formatDate(iso) {
  return new Date(iso).toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

export default function TeamCalendar({ department }) {
  const [entries, setEntries] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    getTeamCalendar(department)
      .then(setEntries)
      .catch((err) => setError(err.message));
  }, [department]);

  if (error) return <p className="status-line status-error">{error}</p>;
  if (!entries) return <div className="empty-state">Loading…</div>;
  if (entries.length === 0) return <div className="empty-state">Nobody's out in {department} right now.</div>;

  return (
    <div className="approval-list">
      {entries.map((e, i) => (
        <div key={i} className="calendar-row">
          <div className="info">
            <span className="name-line">{e.employeeName}</span>
            <div className="meta">
              {formatDate(e.startDate)} – {formatDate(e.endDate)} · {e.type}
            </div>
          </div>
        </div>
      ))}
    </div>
  );
}
