import { useState } from "react";
import PendingApprovalsList from "./PendingApprovalsList";
import CreateStaffForm from "./CreateStaffForm";
import RequestLeaveForm from "./RequestLeaveForm";
import MyRequestsList from "./MyRequestsList";
import EmployeeDirectory from "./EmployeeDirectory";
import TeamCalendar from "./TeamCalendar";
import { DEPARTMENTS } from "../departmentManagers";

const TABS = ["Docket", "My leave", "Directory", "Calendar", "Staff"];

export default function HrPanel({ session, onLogOut }) {
  const [tab, setTab] = useState("Docket");
  const [calendarDept, setCalendarDept] = useState(DEPARTMENTS[0]);
  const [refreshKey, setRefreshKey] = useState(0);

  return (
    <div className="panel">
      <div className="section-header" style={{ marginBottom: 16 }}>
        <div className="section-title">
          <h2>{session.fullName}</h2>
          <p className="panel-sub" style={{ borderBottom: "none", paddingBottom: 0, margin: 0 }}>
            HR — sign-off deducts balance on approval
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

      {tab === "Docket" && <PendingApprovalsList stage="HR" />}

      {tab === "My leave" && (
        <div className="layout">
          <div>
            <h2 style={{ fontSize: 14 }}>Requisition slip</h2>
            <p className="panel-sub">HR takes leave too — same command, same invariants.</p>
            <RequestLeaveForm onSubmitted={() => setRefreshKey((k) => k + 1)} />
          </div>
          <div>
            <h2 style={{ fontSize: 14 }}>My requests</h2>
            <MyRequestsList refreshKey={refreshKey} />
          </div>
        </div>
      )}

      {tab === "Directory" && (
        <>
          <p className="panel-sub">Entitlements are HR-managed — adjust anyone's annual allowance here.</p>
          <EmployeeDirectory />
        </>
      )}

      {tab === "Calendar" && (
        <>
          <div className="field" style={{ maxWidth: 220 }}>
            <label htmlFor="calendarDept">Department</label>
            <select id="calendarDept" value={calendarDept} onChange={(e) => setCalendarDept(e.target.value)}>
              {DEPARTMENTS.map((d) => (
                <option key={d} value={d}>{d}</option>
              ))}
            </select>
          </div>
          <TeamCalendar department={calendarDept} />
        </>
      )}

      {tab === "Staff" && (
        <>
          <p className="panel-sub">Only HR can create Manager or HR accounts once the system is set up.</p>
          <CreateStaffForm />
        </>
      )}
    </div>
  );
}
