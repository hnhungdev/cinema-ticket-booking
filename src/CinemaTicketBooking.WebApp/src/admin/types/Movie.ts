export type MovieStatus = "Upcoming" | "NowShowing" | "NoShow";

export type MovieGenre =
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
  officialTrailerUrl?: string | null;
  duration: number;
  genre: MovieGenre;
  status: MovieStatus;
  releaseDate: string;
  endDate: string | null;
}

export interface CreateMovieDto {
  name: string;
  description: string;
  imageUrl: string;
  studio: string;
  director: string;
  officialTrailerUrl?: string | null;
  duration: number;
  genre: MovieGenre;
  releaseDate: string;
  endDate: string | null;
}

export interface UpdateMovieDto {
  name: string;
  description: string;
  imageUrl: string;
  studio: string;
  director: string;
  officialTrailerUrl?: string | null;
  duration: number;
  genre: MovieGenre;
}

export interface UpdateReleasePeriodDto {
  releaseDate: string;
  endDate: string | null;
}

export type GetMovieRequest = {
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
  status?: MovieStatus;
};
