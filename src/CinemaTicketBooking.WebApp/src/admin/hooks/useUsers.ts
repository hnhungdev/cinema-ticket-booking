import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  CreateUserDto,
  GetUsersRequest,
  ResetPasswordDto,
  UpdateUserDto,
} from "../types/User";
import {
  getUsers,
  createUser,
  updateUser,
  lockUser,
  unlockUser,
  resetUserPassword,
  getAvailableRoles,
} from "../apis/userApi";

export const ADMIN_USERS_QUERY_KEY = ["admin", "users"] as const;

export interface UseUsersParams {
  pageNumber: number;
  pageSize: number;
  search?: string;
  roleFilter?: string;
  statusFilter?: string;
}

export function useUsers(params: UseUsersParams) {
  const request: GetUsersRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    searchTerm: params.search?.trim() || undefined,
    role: params.roleFilter !== "all" ? params.roleFilter : undefined,
    status:
      params.statusFilter === "locked"
        ? "locked"
        : params.statusFilter === "active"
          ? "active"
          : undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_USERS_QUERY_KEY, params],
    queryFn: () => getUsers(request),
    placeholderData: keepPreviousData,
  });
}

export function useAvailableRoles() {
  return useQuery({
    queryKey: ["admin", "roles-dropdown"],
    queryFn: () => getAvailableRoles(),
    staleTime: 1000 * 60 * 5,
  });
}

export function useCreateUserMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateUserDto) => createUser(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_USERS_QUERY_KEY });
    },
  });
}

export function useUpdateUserMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateUserDto }) =>
      updateUser(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_USERS_QUERY_KEY });
    },
  });
}

export function useLockUserMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (userId: string) => lockUser(userId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_USERS_QUERY_KEY });
    },
  });
}

export function useUnlockUserMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (userId: string) => unlockUser(userId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_USERS_QUERY_KEY });
    },
  });
}

export function useResetPasswordMutation() {
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: ResetPasswordDto }) =>
      resetUserPassword(id, data),
  });
}
