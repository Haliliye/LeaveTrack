import { useState, useEffect, useCallback } from "react";
import { getMyLeaveHistory, cancelLeaveRequest } from "../api/leaveRequestsApi";
import AuditTrail from "./AuditTrail";

const STATUS_LABELS = {
  PendingManagerApproval: "Awaiting manager",
  PendingHrApproval: "Awaiting HR",
  Approved: "Approved",
  Rejected: "Rejected",
  Cancelled: "Cancelled",
};

const CANCELLABLE_STATUSES = ["PendingManagerApproval", "PendingHrApproval", "Approved"];

function formatDate(iso) {
  return new Date(iso).toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

export default function MyRequestsList({ refreshKey }) {
  const [data, setData] = useState(null);
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState(null);
  const [expandedId, setExpandedId] = useState(null);

  const load = useCallback(async () => {
    try {
      const result = await getMyLeaveHistory();
      setData(result);
    } catch (err) {
      setError(err.message);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load, refreshKey]);

  async function handleCancel(id) {
    setBusyId(id);
    setError("");
    try {
      await cancelLeaveRequest({ leaveRequestId: id });
      await load();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusyId(null);
    }
  }

  if (error) return <p className="status-line status-error">{error}</p>;
  if (!data) return <div className="empty-state">Loading…</div>;

  return (
    <div>
      <div className="balance-strip">
        <div>
          <span className="figure">{data.remainingDays}</span>
          remaining
        </div>
        <div>
          <span className="figure">{data.usedDays}</span>
          used
        </div>
        <div>
          <span className="figure">{data.totalAnnualDays}</span>
          annual total
        </div>
      </div>

      {data.requests.length === 0 && <div className="empty-state">No requests filed yet.</div>}

      {data.requests.length > 0 && (
        <div className="my-requests-list">
          {data.requests.map((r) => (
            <div key={r.id} className="my-request-row expandable">
              <div className="row-main">
                <div className="info">
                  <span className={`status-badge status-${r.status.toLowerCase()}`}>
                    {STATUS_LABELS[r.status] ?? r.status}
                  </span>
                  <div className="meta">
                    {formatDate(r.startDate)} – {formatDate(r.endDate)} · {r.totalDays}d · {r.type}
                    {r.decisionReason ? ` · "${r.decisionReason}"` : ""}
                  </div>
                </div>
                <div className="row-actions">
                  <button
                    className="btn btn-ghost btn-sm"
                    onClick={() => setExpandedId(expandedId === r.id ? null : r.id)}
                  >
                    {expandedId === r.id ? "Hide history" : "History"}
                  </button>
                  {CANCELLABLE_STATUSES.includes(r.status) && (
                    <button
                      className="btn btn-danger btn-sm"
                      disabled={busyId === r.id}
                      onClick={() => handleCancel(r.id)}
                    >
                      Cancel
                    </button>
                  )}
                </div>
              </div>
              {expandedId === r.id && <AuditTrail leaveRequestId={r.id} />}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
