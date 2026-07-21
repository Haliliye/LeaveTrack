import { useState } from "react";
import RequestLeaveForm from "./RequestLeaveForm";
import MyRequestsList from "./MyRequestsList";
import TeamCalendar from "./TeamCalendar";

const TABS = ["Request leave", "My requests", "Calendar"];

export default function EmployeePanel({ session, onLogOut }) {
  const [tab, setTab] = useState("Request leave");
  const [refreshKey, setRefreshKey] = useState(0);

  return (
    <div className="panel">
      <div className="section-header" style={{ marginBottom: 16 }}>
        <div className="section-title">
          <h2>{session.fullName}</h2>
          <p className="panel-sub" style={{ borderBottom: "none", paddingBottom: 0, margin: 0 }}>
            {session.department}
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

      {tab === "Request leave" && (
        <div className="slip">
          <p className="panel-sub">Command side — hits the domain's invariants (balance, overlap).</p>
          <RequestLeaveForm
            onSubmitted={() => {
              setRefreshKey((k) => k + 1);
              setTab("My requests");
            }}
          />
        </div>
      )}

      {tab === "My requests" && (
        <>
          <p className="panel-sub">Query side — your own history and current balance.</p>
          <MyRequestsList refreshKey={refreshKey} />
        </>
      )}

      {tab === "Calendar" && <TeamCalendar department={session.department} />}
    </div>
  );
}
