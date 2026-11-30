import { useQuery } from "@tanstack/react-query";
import {
  getMovies,
  getMovieById,
  getUpcomingAndNowShowingMovies,
} from "../apis/movieApi";

export const CUSTOMER_MOVIES_KEY = ["customer", "movies"] as const;

export function useUpcomingAndNowShowingMovies() {
  return useQuery({
    queryKey: [...CUSTOMER_MOVIES_KEY, "upcoming-now-showing"],
    queryFn: getUpcomingAndNowShowingMovies,
    staleTime: 5 * 60 * 1000,
  });
}

export function useCustomerMovies() {
  return useQuery({
    queryKey: [...CUSTOMER_MOVIES_KEY, "all"],
    queryFn: getMovies,
    staleTime: 5 * 60 * 1000,
  });
}

export function useCustomerMovieById(movieId?: string | null) {
  return useQuery({
    queryKey: [...CUSTOMER_MOVIES_KEY, "detail", movieId],
    queryFn: () => getMovieById(movieId!),
    enabled: Boolean(movieId),
    staleTime: 5 * 60 * 1000,
  });
}
