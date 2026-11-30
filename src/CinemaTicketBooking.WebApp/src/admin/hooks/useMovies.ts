import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  CreateMovieDto,
  GetMovieRequest,
  MovieStatus,
  UpdateMovieDto,
  UpdateReleasePeriodDto,
} from "../types/Movie";
import {
  getMovies,
  createMovie,
  updateMovie,
  updateReleasePeriod,
  deleteMovie,
} from "../apis/movieApi";

export const ADMIN_MOVIES_QUERY_KEY = ["admin", "movies"] as const;

export interface UseMoviesParams {
  pageNumber: number;
  pageSize: number;
  search?: string;
  statusFilter?: string;
}

export function useMovies(params: UseMoviesParams) {
  const request: GetMovieRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    searchTerm: params.search?.trim() || undefined,
    status:
      params.statusFilter !== "all"
        ? (params.statusFilter as MovieStatus)
        : undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_MOVIES_QUERY_KEY, params],
    queryFn: async () => {
      const res = await getMovies(request);
      return {
        items: res.items || [],
        totalItems: res.totalItems || res.items?.length || 0,
        totalPages: res.totalPages || 1,
      };
    },
    placeholderData: keepPreviousData,
  });
}

export function useCreateMovieMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateMovieDto) => createMovie(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_MOVIES_QUERY_KEY });
    },
  });
}

export function useUpdateMovieMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateMovieDto }) =>
      updateMovie(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_MOVIES_QUERY_KEY });
    },
  });
}

export function useUpdateReleasePeriodMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateReleasePeriodDto }) =>
      updateReleasePeriod(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_MOVIES_QUERY_KEY });
    },
  });
}

export function useDeleteMovieMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteMovie(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_MOVIES_QUERY_KEY });
    },
  });
}
