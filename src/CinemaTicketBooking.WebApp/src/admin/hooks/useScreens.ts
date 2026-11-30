import { useEffect } from "react";
import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  CreateScreenDto,
  GetScreenRequest,
  UpdateScreenDto,
} from "../types/Screen";
import {
  getScreens,
  getScreenById,
  createScreen,
  updateScreen,
  //deleteScreen,
  activateScreen,
  deactivateScreen,
} from "../apis/screenApi";
import { getCinemas } from "../apis/cinemaApi";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import { useToast } from "../../shared/contexts/ToastContext";

export const ADMIN_SCREENS_QUERY_KEY = ["admin", "screens"] as const;

export interface UseScreensParams {
  pageNumber: number;
  pageSize: number;
  cinemaId?: string;
  search?: string;
}

export function useScreens(params: UseScreensParams) {
  const request: GetScreenRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    cinemaId: params.cinemaId !== "all" ? params.cinemaId : undefined,
    searchTerm: params.search?.trim() || undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_SCREENS_QUERY_KEY, params],
    queryFn: () => getScreens(request),
    placeholderData: keepPreviousData,
  });
}

export function useScreenDetail(screenId: string | null, enabled = true) {
  return useQuery({
    queryKey: [...ADMIN_SCREENS_QUERY_KEY, "detail", screenId],
    queryFn: () => (screenId ? getScreenById(screenId) : null),
    enabled: !!screenId && enabled,
  });
}

export function useCinemasList() {
  const { error: toastError } = useToast();
  const query = useQuery({
    queryKey: ["admin", "cinemas-list"],
    queryFn: async () => {
      const res = await getCinemas({ pageNumber: 1, pageSize: 100 });
      return res.items || [];
    },
    staleTime: 1000 * 60 * 5,
  });

  useEffect(() => {
    if (query.error) {
      toastError(
        getApiErrorMessage(query.error, "Không thể tải danh sách rạp."),
      );
    }
  }, [query.error, toastError]);

  return query;
}

export function useCreateScreenMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateScreenDto) => createScreen(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_SCREENS_QUERY_KEY });
    },
  });
}

export function useUpdateScreenMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateScreenDto }) =>
      updateScreen(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_SCREENS_QUERY_KEY });
    },
  });
}

// export function useDeleteScreenMutation() {
//   const queryClient = useQueryClient();
//   return useMutation({
//     mutationFn: (id: string) => deleteScreen(id),
//     onSuccess: () => {
//       queryClient.invalidateQueries({ queryKey: ADMIN_SCREENS_QUERY_KEY });
//     },
//   });
// }

export function useToggleScreenStatusMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, isActive }: { id: string; isActive: boolean }) => {
      if (isActive) {
        await deactivateScreen(id);
      } else {
        await activateScreen(id);
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_SCREENS_QUERY_KEY });
    },
  });
}

