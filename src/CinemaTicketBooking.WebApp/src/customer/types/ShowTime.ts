export type ApiScreenTypes = "TwoD" | "ThreeD" | "IMAX";

export type ApiSeatStatus = "Available" | "Locked" | "Sold" | "Disabled";

export type ApiSeatTypes = "Regular" | "VIP" | "SweetBox";

export type ShowTimeDto = {
  id: string;
  movieId: string;
  movieName: string;
  screenId: string;
  screenCode: string;
  cinemaId: string;
  cinemaName: string;
  cinemaAddress: string;
  movieImageUrl: string;
  movieGenre: string;
  movieDuration: number;
  date: string;
  startAt: string;
  endAt: string;
  seatCount: number;
  availableSeatCount: number;
  format: ApiScreenTypes;
  createdAt: string;
};

export type ShowTimeSeatDto = {
  id: string;
  code: string;
  row: number;
  column: number;
  colSpan: number;
  type: ApiSeatTypes;
  price: number;
  status: ApiSeatStatus;
  lockedBy?: string | null;
  bookingId?: string | null;
};

export type ShowTimeDetailDto = ShowTimeDto & {
  rowCount: number;
  columnCount: number;
  seatMap: string;
  seats: ShowTimeSeatDto[];
};

export type SeatStatusChangedRealtimeEvent = {
  showTimeId: string;
  seatId: string;
  seatCode: string;
  status: ApiSeatStatus;
  lockedBy?: string | null;
  bookingId?: string | null;
};
