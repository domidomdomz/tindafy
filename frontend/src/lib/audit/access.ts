/** Owners can view the append-only audit log. */
export function hasAuditAccess(role: string): boolean {
  return role === "Owner";
}
