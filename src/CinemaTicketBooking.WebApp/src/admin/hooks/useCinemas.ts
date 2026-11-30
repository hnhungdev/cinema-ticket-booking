import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  CreateCinemaDto,
  GetCinemaRequest,
  UpdateCinemaDto,
} from "../types/Cinema";
import {
  getCinemas,
  createCinema,
  updateCinema,
  activateCinema,
  deactivateCinema,
} from "../apis/cinemaApi";

export const ADMIN_CINEMAS_QUERY_KEY = ["admin", "cinemas"] as const;

export interface UseCinemasParams {
  pageNumber: number;
  pageSize: number;
  search?: string;
  statusFilter?: "all" | "active" | "inactive";
}

export function useCinemas(params: UseCinemasParams) {
  const request: GetCinemaRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    searchTerm: params.search?.trim() || undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_CINEMAS_QUERY_KEY, params],
    queryFn: async () => {
      const res = await getCinemas(request);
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

export function useCreateCinemaMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateCinemaDto) => createCinema(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CINEMAS_QUERY_KEY });
    },
  });
}

export function useUpdateCinemaMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateCinemaDto }) =>
      updateCinema(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CINEMAS_QUERY_KEY });
    },
  });
}

export function useToggleCinemaStatusMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, isActive }: { id: string; isActive: boolean }) => {
      if (isActive) {
        await deactivateCinema(id);
      } else {
        await activateCinema(id);
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_CINEMAS_QUERY_KEY });
    },
  });
}
