export interface UserDto {
  id: string;
  email: string | null;
  userName?: string;
  isLockedOut: boolean;
  createdAt: string;
  role: string;
  roleId?: string;
  fullName: string | null;
  phoneNumber: string | null;
}

export interface SelectedRoleDto {
  id: string;
  name: string;
}

export interface CreateUserDto {
  email: string;
  password: string;
  fullName: string;
  roleId: string;
}

export interface UpdateUserDto {
  fullName: string;
  roleId: string;
}

export interface ResetPasswordDto {
  newPassword: string;
}

export interface GetUsersRequest {
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
  role?: string;
  status?: "all" | "active" | "locked";
}
