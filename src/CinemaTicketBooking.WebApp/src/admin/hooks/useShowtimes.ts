import {
  useQuery,
  useMutation,
  useQueryClient,
} from "@tanstack/react-query";
import type {
  CreateShowTimeDto,
} from "../types/ShowTime";
import {
  getShowtimeCalendar,
  createShowtime,
  deleteShowtime,
  getMasterDataForCreate,
  getShowtimeSeatData,
} from "../apis/showtimeApi";

export const ADMIN_SHOWTIMES_QUERY_KEY = ["admin", "showtimes"] as const;

export function useShowtimeCalendar(date: string) {
  return useQuery({
    queryKey: [...ADMIN_SHOWTIMES_QUERY_KEY, "calendar", date],
    queryFn: () => getShowtimeCalendar(date),
  });
}

export function useShowtimeMasterData() {
  return useQuery({
    queryKey: [...ADMIN_SHOWTIMES_QUERY_KEY, "master-data"],
    queryFn: () => getMasterDataForCreate(),
    staleTime: 1000 * 60 * 5,
  });
}

export function useShowtimeSeats(showtimeId: string | null, enabled = true) {
  return useQuery({
    queryKey: [...ADMIN_SHOWTIMES_QUERY_KEY, "seats", showtimeId],
    queryFn: () => (showtimeId ? getShowtimeSeatData(showtimeId) : null),
    enabled: !!showtimeId && enabled,
  });
}

export function useCreateShowtimeMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateShowTimeDto) => createShowtime(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_SHOWTIMES_QUERY_KEY });
    },
  });
}

export function useDeleteShowtimeMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteShowtime(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_SHOWTIMES_QUERY_KEY });
    },
  });
}
