import { useState } from "react";
import RegisterForm from "./RegisterForm";
import { login } from "../api/leaveRequestsApi";

export default function LoginScreen({ onLoggedIn }) {
  const [mode, setMode] = useState("login"); // "login" | "register"
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [status, setStatus] = useState({ state: "idle", message: "" });

  async function handleLogin(e) {
    e.preventDefault();
    setStatus({ state: "submitting", message: "" });
    try {
      const session = await login({ email, password });
      onLoggedIn(session);
    } catch (err) {
      setStatus({ state: "error", message: err.message });
    }
  }

  return (
    <div className="app-shell login-shell">
      <header className="app-header">
        <div className="masthead">
          <h1>LeaveTrack</h1>
          <span className="tagline">requisition &amp; approval register — form LT-100</span>
        </div>
        <div className="form-number">
          REV. 2026-07
          <br />
          CQRS / DDD ED.
        </div>
      </header>

      <div className="panel">
        <div className="tabs" style={{ marginBottom: 20 }}>
          <button type="button" className={`tab ${mode === "login" ? "active" : ""}`} onClick={() => setMode("login")}>
            Sign in
          </button>
          <button
            type="button"
            className={`tab ${mode === "register" ? "active" : ""}`}
            onClick={() => setMode("register")}
          >
            New account
          </button>
        </div>

        {mode === "login" ? (
          <>
            <h2>Sign in</h2>
            <p className="panel-sub">Employee, Manager, and HR all sign in the same way — your role decides what you see.</p>
            <form onSubmit={handleLogin}>
              <div className="field">
                <label htmlFor="email">Email</label>
                <input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
              </div>
              <div className="field">
                <label htmlFor="password">Password</label>
                <input
                  id="password"
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  required
                />
              </div>
              <button type="submit" className="btn btn-primary btn-block" disabled={status.state === "submitting"}>
                {status.state === "submitting" ? "Signing in…" : "Sign in"}
              </button>
              {status.state === "error" && <p className="status-line status-error">{status.message}</p>}
            </form>
          </>
        ) : (
          <>
            <h2>Create an account</h2>
            <p className="panel-sub">No admin approval needed for this demo — pick your role and go.</p>
            <RegisterForm onLoggedIn={onLoggedIn} />
          </>
        )}
      </div>
    </div>
  );
}
