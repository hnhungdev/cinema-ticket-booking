export const AdminPermissions = {
  dashboard: "dashboard.view",
  bookings: "bookings.view",
  movies: "movies.view",
  cinemas: "cinemas.view",
  screens: "screens.view",
  showtimes: "showtimes.view",
  pricing: "pricing_policies.view",
  concessions: "concessions.view",
  users: "users_system.view",
  roles: "users_system.view",
} as const;

export function hasPermission(
  permissions: readonly string[] | undefined,
  requiredPermission: string,
): boolean {
  return (
    permissions?.some(
      (permission) =>
        permission.toLowerCase() === requiredPermission.toLowerCase(),
    ) ?? false
  );
}

export function hasAnyPermission(
  permissions: readonly string[] | undefined,
  requiredPermissions: readonly string[],
): boolean {
  return requiredPermissions.some((permission) =>
    hasPermission(permissions, permission),
  );
}
