export function hasInventoryAccess(role: string): boolean {
  return role === "Owner" || role === "Manager" || role === "Inventory";
}

export function hasManagerAccess(role: string): boolean {
  return role === "Owner" || role === "Manager";
}
