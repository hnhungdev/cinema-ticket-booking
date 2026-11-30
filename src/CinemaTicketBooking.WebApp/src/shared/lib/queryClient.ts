import { QueryClient } from "@tanstack/react-query";

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 1000 * 60 * 2, // 2 phút cache tươi
      gcTime: 1000 * 60 * 10, // 10 phút lưu cache trong bộ nhớ
      refetchOnWindowFocus: false, // không tự refetch phiền phức khi chuyển tab trình duyệt
      retry: 1, // retry 1 lần nếu mạng lag
    },
  },
});
