export interface DashboardSummaryDto {
  todayRevenue: number;
  todayTickets: number;
  todayConcessionRevenue: number;
  totalNowShowingMovies: number;
  revenueTrend: number;
  ticketTrend: number;
  concessionTrend: number;
}

export interface RevenueChartDto {
  labels: string[];
  data: number[];
}

export interface CinemaRevenueDto {
  cinemaName: string;
  revenue: number;
  percentage: number;
}

export interface MoviePerformanceDto {
  movieId: string;
  title: string;
  thumbnailUrl: string;
  genre: string;
  releaseDate: string;
  revenue: number;
  ticketsSold: number;
}

export interface DashboardData {
  summary: DashboardSummaryDto;
  weeklyRevenueChart: RevenueChartDto;
  monthlyRevenueChart: RevenueChartDto;
  yearlyRevenueChart: RevenueChartDto;
  cinemaRevenues: CinemaRevenueDto[];
  topMovies: MoviePerformanceDto[];
}
