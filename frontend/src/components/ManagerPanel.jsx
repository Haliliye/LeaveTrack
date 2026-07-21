import { useState } from "react";
import PendingApprovalsList from "./PendingApprovalsList";
import RequestLeaveForm from "./RequestLeaveForm";
import MyRequestsList from "./MyRequestsList";
import TeamCalendar from "./TeamCalendar";

const TABS = ["Docket", "My leave", "Calendar"];

export default function ManagerPanel({ session, onLogOut }) {
  const [tab, setTab] = useState("Docket");
  const [refreshKey, setRefreshKey] = useState(0);

  return (
    <div className="panel">
      <div className="section-header" style={{ marginBottom: 16 }}>
        <div className="section-title">
          <h2>{session.fullName}</h2>
          <p className="panel-sub" style={{ borderBottom: "none", paddingBottom: 0, margin: 0 }}>
            Manager, {session.department}
          </p>
        </div>
        <div className="section-actions">
          <button type="button" className="btn btn-ghost btn-sm" onClick={onLogOut}>
            Sign out
          </button>
        </div>
      </div>

      <div className="panel-tabs">
        {TABS.map((t) => (
          <button key={t} className={`panel-tab ${tab === t ? "active" : ""}`} onClick={() => setTab(t)}>
            {t}
          </button>
        ))}
      </div>

      {tab === "Docket" && <PendingApprovalsList stage="Manager" />}

      {tab === "My leave" && (
        <div className="layout">
          <div>
            <h2 style={{ fontSize: 14 }}>Requisition slip</h2>
            <p className="panel-sub">Managers take leave too — same command, same invariants.</p>
            <RequestLeaveForm onSubmitted={() => setRefreshKey((k) => k + 1)} />
          </div>
          <div>
            <h2 style={{ fontSize: 14 }}>My requests</h2>
            <p className="panel-sub">Goes to your own manager's queue, if you have one on file.</p>
            <MyRequestsList refreshKey={refreshKey} />
          </div>
        </div>
      )}

      {tab === "Calendar" && <TeamCalendar department={session.department} />}
    </div>
  );
}
