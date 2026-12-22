/** Owner/Manager can view dashboard KPIs and sales/inventory reports. */
export function hasReportsAccess(role: string): boolean {
  return role === "Owner" || role === "Manager";
}
