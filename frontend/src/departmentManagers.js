// Departments available at registration. Manager assignment is now real —
// picked from actual registered manager accounts via
// GET /api/employees/managers?department=X — so no fixed ids live here
// anymore, just the list of valid department names.
export const DEPARTMENTS = ["Engineering", "Sales", "Design", "Support"];

export const ROLE_VALUES = {
  Employee: 0,
  Manager: 1,
  Hr: 2,
};

// Entitlement is HR-managed (M3) — new accounts start with this default
// and HR adjusts it afterward from the Employee Directory, rather than
// letting anyone set their own annual leave allowance at signup.
export const DEFAULT_ANNUAL_DAYS = 20;
