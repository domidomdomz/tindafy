export function hasCrmAccess(role: string): boolean {
  return role === "Owner" || role === "Manager" || role === "Cashier";
}
