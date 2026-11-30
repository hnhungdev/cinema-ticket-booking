import { httpClient } from "../../shared/apis/httpClient";
import type {
  RoleManagementDto,
  UpdateRolePermissionsDto,
} from "../types/Role";

export async function getRoleManagement(): Promise<RoleManagementDto> {
  const response = await httpClient.get<RoleManagementDto>("/api/admin/roles");
  return response.data;
}

export async function updateRolePermissions(
  roleId: string,
  permissionNames: string[],
): Promise<void> {
  const body: UpdateRolePermissionsDto = {
    permissionNames,
  };
  await httpClient.put(`/api/admin/roles/${roleId}/permissions`, body);
}
