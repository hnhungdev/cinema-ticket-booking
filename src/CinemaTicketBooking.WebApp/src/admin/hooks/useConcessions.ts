import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  ConcessionDto,
  CreateConcessionDto,
  GetConcessionsRequest,
  UpdateConcessionDto,
} from "../types/Concession";
import {
  getAdminConcessions,
  createConcession,
  updateConcession,
  deleteConcession,
  activateConcession,
  deactivateConcession,
} from "../apis/concessionApi";

export const ADMIN_CONCESSIONS_QUERY_KEY = ["admin", "concessions"] as const;

export interface UseConcessionsParams {
  pageNumber: number;
  pageSize: number;
  search?: string;
  statusFilter?: "all" | "active" | "inactive";
}

export function useConcessions(params: UseConcessionsParams) {
  const request: GetConcessionsRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    searchTerm: params.search?.trim() || undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_CONCESSIONS_QUERY_KEY, params],
    queryFn: async () => {
      const res = await getAdminConcessions(request);
      let items = res.items || [];
      if (params.statusFilter === "active") {
        items = items.filter((c) => c.isActive);
      } else if (params.statusFilter === "inactive") {
        items = items.filter((c) => !c.isActive);
      }
      return {
        items,
        totalItems: res.totalItems || items.length,
        totalPages: res.totalPages || 1,
      };
    },
    placeholderData: keepPreviousData,
  });
}

export function useCreateConcessionMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateConcessionDto) => createConcession(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CONCESSIONS_QUERY_KEY });
    },
  });
}

export function useUpdateConcessionMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateConcessionDto }) =>
      updateConcession(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CONCESSIONS_QUERY_KEY });
    },
  });
}

export function useDeleteConcessionMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteConcession(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CONCESSIONS_QUERY_KEY });
    },
  });
}

export function useToggleConcessionStatusMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (concession: ConcessionDto) => {
      if (concession.isActive) {
        await deactivateConcession(concession.id);
      } else {
        await activateConcession(concession.id);
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CONCESSIONS_QUERY_KEY });
    },
  });
}
