export function hasPosAccess(role: string): boolean {
  return role === "Owner" || role === "Manager" || role === "Cashier";
}
