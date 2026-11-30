export interface PermissionDto {
  name: string;
  displayName: string;
}

export interface PermissionGroupDto {
  name: string;
  permissions: PermissionDto[];
}

export interface RoleDto {
  id: string;
  name: string;
  displayName: string;
  permissionCount: number;
}

export interface RoleManagementDto {
  roles: RoleDto[];
  permissions: PermissionDto[];
  rolePermissions: Record<string, string[]>;
}

export interface UpdateRolePermissionsDto {
  permissionNames: string[];
}
