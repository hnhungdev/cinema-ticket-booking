export type ApiMovieStatus = "Upcoming" | "NowShowing" | "NoShow";

export type ApiMovieGenre =
  | "Action"
  | "Comedy"
  | "Drama"
  | "Horror"
  | "SciFi"
  | "Romance"
  | "Thriller"
  | "Animation"
  | "Documentary"
  | "Fantasy"
  | "Crime";

export interface MovieDto {
  id: string;
  name: string;
  description: string;
  imageUrl: string;
  studio: string;
  director: string;
  officialTrailerUrl: string | null;
  duration: number;
  genre: ApiMovieGenre;
  status: ApiMovieStatus;
  releaseDate: string;
}

const movieStatusLabels: Record<ApiMovieStatus, string> = {
  Upcoming: "Sắp chiếu",
  NowShowing: "Đang chiếu",
  NoShow: "Ngừng chiếu",
};

export function movieStatusLabel(status: ApiMovieStatus) {
  return movieStatusLabels[status];
}
