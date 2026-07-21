import { useState, useEffect } from "react";
import {
  getPendingForManager,
  getPendingForHr,
  approveByManager,
  approveByHr,
  rejectLeaveRequest,
} from "../api/leaveRequestsApi";

const STAMP_DURATION_MS = 650;
const PAGE_SIZE = 10;

function formatDate(iso) {
  return new Date(iso).toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

/**
 * A single-stage approval queue. Which stage depends entirely on who's
 * signed in (Manager or Hr) — the bearer token decides what the server
 * returns, this component doesn't pass any identity of its own.
 */
export default function PendingApprovalsList({ stage }) {
  const [items, setItems] = useState(null); // null = not loaded yet
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [rejectingId, setRejectingId] = useState(null);
  const [reason, setReason] = useState("");
  const [busyId, setBusyId] = useState(null);
  const [stampedId, setStampedId] = useState(null); // { id, kind: 'approved' | 'hr' | 'rejected' }

  async function load(targetPage = page) {
    setLoading(true);
    setError("");
    try {
      const result =
        stage === "Manager" ? await getPendingForManager(targetPage, PAGE_SIZE) : await getPendingForHr(targetPage, PAGE_SIZE);
      setItems(result.items);
      setTotalCount(result.totalCount);
      setPage(result.page);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    setPage(1);
    load(1);
    setRejectingId(null);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [stage]);

  function landStampThen(id, kind, after) {
    setStampedId({ id, kind });
    window.setTimeout(() => {
      setStampedId(null);
      after();
    }, STAMP_DURATION_MS);
  }

  async function handleApprove(item) {
    setBusyId(item.leaveRequestId);
    setError("");
    try {
      if (stage === "Manager") {
        await approveByManager({ leaveRequestId: item.leaveRequestId });
        landStampThen(item.leaveRequestId, "hr", () => load());
      } else {
        await approveByHr({ leaveRequestId: item.leaveRequestId });
        landStampThen(item.leaveRequestId, "approved", () => load());
      }
    } catch (err) {
      setError(err.message);
      setBusyId(null);
    }
  }

  async function handleConfirmReject(item) {
    setBusyId(item.leaveRequestId);
    setError("");
    try {
      await rejectLeaveRequest({ leaveRequestId: item.leaveRequestId, reason: reason || "No reason given" });
      setRejectingId(null);
      setReason("");
      landStampThen(item.leaveRequestId, "rejected", () => load());
    } catch (err) {
      setError(err.message);
      setBusyId(null);
    }
  }

  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  return (
    <div>
      {error && <p className="status-line status-error">{error}</p>}

      {loading && items === null && <div className="empty-state">Loading…</div>}

      {items !== null && items.length === 0 && !loading && (
        <div className="empty-state">Nothing pending at the {stage} stage right now.</div>
      )}

      {items !== null && items.length > 0 && (
        <>
          <div className="approval-list">
            {items.map((item) => (
              <div key={item.leaveRequestId} className={`approval-card ${stage === "HR" ? "stage-hr" : ""}`}>
                {stampedId?.id === item.leaveRequestId && (
                  <div className="stamp-overlay">
                    <span className={`stamp-mark ${stampedId.kind}`}>
                      {stampedId.kind === "hr" ? "Sent to HR" : stampedId.kind === "approved" ? "Approved" : "Denied"}
                    </span>
                  </div>
                )}

                <div className="info">
                  <div className="name-row">
                    <span className="name">{item.employeeName}</span>
                    <span className="dept">{item.department}</span>
                    <span className={`stage-pill ${stage === "HR" ? "hr" : "manager"}`}>{stage}</span>
                  </div>
                  <div className="meta">
                    {formatDate(item.startDate)} – {formatDate(item.endDate)} · {item.totalDays}d · {item.leaveType}
                  </div>

                  {rejectingId === item.leaveRequestId && (
                    <div className="reject-inline-form">
                      <label htmlFor={`reject-reason-${item.leaveRequestId}`} className="sr-only">
                        Reason for rejecting {item.employeeName}'s request
                      </label>
                      <input
                        id={`reject-reason-${item.leaveRequestId}`}
                        autoFocus
                        placeholder="Reason for rejection"
                        value={reason}
                        onChange={(e) => setReason(e.target.value)}
                        className="reject-input"
                      />
                      <button
                        className="btn btn-danger btn-sm"
                        disabled={busyId === item.leaveRequestId}
                        onClick={() => handleConfirmReject(item)}
                      >
                        Confirm
                      </button>
                      <button className="btn btn-ghost btn-sm" onClick={() => setRejectingId(null)}>
                        Cancel
                      </button>
                    </div>
                  )}
                </div>

                {rejectingId !== item.leaveRequestId && (
                  <div className="card-actions">
                    <button
                      className="btn btn-primary btn-sm"
                      disabled={busyId === item.leaveRequestId}
                      onClick={() => handleApprove(item)}
                    >
                      Approve
                    </button>
                    <button
                      className="btn btn-danger btn-sm"
                      disabled={busyId === item.leaveRequestId}
                      onClick={() => setRejectingId(item.leaveRequestId)}
                    >
                      Reject
                    </button>
                  </div>
                )}
              </div>
            ))}
          </div>

          {totalPages > 1 && (
            <div className="pagination-row">
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                disabled={page <= 1 || loading}
                onClick={() => load(page - 1)}
              >
                ← Previous
              </button>
              <span className="hint" style={{ margin: 0 }}>
                Page {page} of {totalPages} ({totalCount} total)
              </span>
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                disabled={page >= totalPages || loading}
                onClick={() => load(page + 1)}
              >
                Next →
              </button>
            </div>
          )}
        </>
      )}
    </div>
  );
}
