import {
  useQuery,
  useMutation,
  useQueryClient,
} from "@tanstack/react-query";
import {
  getRoleManagement,
  updateRolePermissions,
} from "../apis/roleApi";

export const ADMIN_ROLES_QUERY_KEY = ["admin", "roles"] as const;

export function useRoles() {
  return useQuery({
    queryKey: ADMIN_ROLES_QUERY_KEY,
    queryFn: () => getRoleManagement(),
  });
}

export function useUpdateRolePermissionsMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      roleId,
      permissionNames,
    }: {
      roleId: string;
      permissionNames: string[];
    }) => updateRolePermissions(roleId, permissionNames),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_ROLES_QUERY_KEY });
    },
  });
}
