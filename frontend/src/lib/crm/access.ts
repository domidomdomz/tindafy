export function hasCrmAccess(role: string): boolean {
  return role === "Owner" || role === "Manager" || role === "Cashier";
}

/** Owner/Manager can delete follow-up tasks; cashiers may create/update only. */
export function canDeleteCrmTasks(role: string): boolean {
  return role === "Owner" || role === "Manager";
}
