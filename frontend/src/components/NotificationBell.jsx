import { useState, useEffect } from "react";
import { getMyNotifications, markNotificationRead } from "../api/leaveRequestsApi";

function formatDateTime(iso) {
  return new Date(iso).toLocaleString(undefined, { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
}

export default function NotificationBell() {
  const [notifications, setNotifications] = useState([]);
  const [open, setOpen] = useState(false);

  async function load() {
    try {
      const result = await getMyNotifications();
      setNotifications(result);
    } catch {
      // Notifications are a nice-to-have — a failed fetch here shouldn't
      // interrupt anything else on the page.
    }
  }

  useEffect(() => {
    load();
    const interval = window.setInterval(load, 30000); // light polling, no websocket needed for this scope
    return () => window.clearInterval(interval);
  }, []);

  async function handleMarkRead(id) {
    await markNotificationRead(id);
    load();
  }

  const unreadCount = notifications.filter((n) => !n.read).length;

  return (
    <div className="notification-bell">
      <button type="button" className="btn btn-ghost btn-sm" onClick={() => setOpen((v) => !v)}>
        Notifications{unreadCount > 0 ? ` (${unreadCount})` : ""}
      </button>

      {open && (
        <div className="notification-dropdown">
          {notifications.length === 0 && <p className="hint" style={{ margin: 6 }}>Nothing yet.</p>}
          {notifications.map((n) => (
            <div
              key={n.id}
              className={`notification-row ${n.read ? "read" : ""}`}
              onClick={() => !n.read && handleMarkRead(n.id)}
            >
              <div className="message">{n.message}</div>
              <div className="meta" style={{ marginTop: 3 }}>{formatDateTime(n.createdAtUtc)}</div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
