export interface ShowTimeCalendarModel {
  showtimeId: string;
  movieId: string;
  movieName: string;
  cinemaId: string;
  cinemaName: string;
  screenId: string;
  screenCode: string;
  screenType: number; // 0: 2D, 1: 3D, 2: IMAX
  startAt: string;
  endAt: string;
}

export interface CreateShowTimeDto {
  movieId: string;
  screenId: string;
  startAt: string;
}

export interface ShowtimeMasterDataMovie {
  id: string;
  name: string;
  duration?: number;
}

export interface ShowtimeMasterDataScreen {
  id: string;
  code: string;
  screenType: number;
}

export interface ShowtimeMasterDataCinema {
  id: string;
  name: string;
  screens: ShowtimeMasterDataScreen[];
}

export interface ShowtimeMasterData {
  movies: ShowtimeMasterDataMovie[];
  cinemas: ShowtimeMasterDataCinema[];
}

export type ShowtimeSeatType = "Regular" | "VIP" | "SweetBox" | string;
export type ShowtimeSeatStatus = "Available" | "Locked" | "Sold" | "Disabled";

export interface ShowtimeSeatItemDto {
  id: string;
  code: string;
  row: number;
  column: number;
  colSpan: number;
  type: ShowtimeSeatType;
  status: ShowtimeSeatStatus;
  price?: number;
}

export type BookingStatus = "Pending" | "Confirmed" | "CheckedIn" | "Cancelled" | "Expired" | string;

export interface ShowtimeBookingHistoryItem {
  bookingId: string;
  customerName: string;
  phoneNumber?: string;
  email?: string;
  seatCodes: string[];
  finalAmount: number;
  status: BookingStatus;
  createdAt: string;
}

export interface ShowtimeSeatSelectionData {
  showTime: {
    id: string;
    movieId: string;
    movieName: string;
    cinemaName: string;
    screenCode: string;
    screenType: number;
    startAt: string;
    endAt?: string;
    rowCount: number;
    columnCount: number;
    seats: ShowtimeSeatItemDto[];
  };
  bookingHistory?: ShowtimeBookingHistoryItem[];
}
