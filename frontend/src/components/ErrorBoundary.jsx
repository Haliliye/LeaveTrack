import { Component } from "react";

/// A render error anywhere in the tree (a bad API response shape, a
/// null-reference in a component, etc.) would otherwise unmount the
/// entire app and leave a blank white page with no explanation. This
/// catches that and shows something actionable instead. Must be a class
/// component — error boundaries aren't expressible with hooks.
export default class ErrorBoundary extends Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false, error: null };
  }

  static getDerivedStateFromError(error) {
    return { hasError: true, error };
  }

  componentDidCatch(error, info) {
    console.error("LeaveTrack crashed:", error, info);
  }

  render() {
    if (this.state.hasError) {
      return (
        <div className="app-shell">
          <div className="panel" style={{ maxWidth: 480, margin: "80px auto" }}>
            <h2>Something went wrong</h2>
            <p className="panel-sub" style={{ borderBottom: "none" }}>
              {this.state.error?.message || "An unexpected error occurred."}
            </p>
            <button type="button" className="btn btn-primary" onClick={() => window.location.reload()}>
              Reload
            </button>
          </div>
        </div>
      );
    }

    return this.props.children;
  }
}
