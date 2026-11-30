import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  CreateUserDto,
  GetUsersRequest,
  ResetPasswordDto,
  SelectedRoleDto,
  UpdateUserDto,
  UserDto,
} from "../types/User";

export async function getUsers(
  request: GetUsersRequest = {},
): Promise<PagedResult<UserDto>> {
  const params = {
    pageNumber: request.pageNumber ?? 1,
    pageSize: request.pageSize ?? 10,
    searchTerm: request.searchTerm || undefined,
    role: request.role && request.role !== "all" ? request.role : undefined,
    status: request.status && request.status !== "all" ? request.status : undefined,
  };

  const response = await httpClient.get<PagedResult<UserDto>>(
    `/api/admin/users`,
    {
      params,
    },
  );
  return response.data;
}

export async function getAvailableRoles(): Promise<SelectedRoleDto[]> {
  const response = await httpClient.get<SelectedRoleDto[]>(
    "/api/admin/roles/dropdown",
  );
  return response.data;
}

export async function createUser(
  dto: CreateUserDto,
): Promise<{ success: boolean; message: string }> {
  const response = await httpClient.post<{
    success: boolean;
    message: string;
  }>(`/api/admin/users`, dto);
  return response.data;
}

export async function updateUser(
  userId: string,
  dto: UpdateUserDto,
): Promise<void> {
  await httpClient.put(`/api/admin/users/${userId}`, dto);
}

export async function lockUser(userId: string): Promise<void> {
  await httpClient.patch(`/api/admin/users/${userId}/lock`);
}

export async function unlockUser(userId: string): Promise<void> {
  await httpClient.patch(`/api/admin/users/${userId}/unlock`);
}

export async function resetUserPassword(
  userId: string,
  dto: ResetPasswordDto,
): Promise<void> {
  await httpClient.patch(`/api/admin/users/${userId}/reset-password`, dto);
}
