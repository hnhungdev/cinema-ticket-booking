export type ScreenType = "TwoD" | "ThreeD" | "IMAX";

export const ScreenTypeName: Record<string, string> = {
  TwoD: "2D",
  ThreeD: "3D",
  IMAX: "IMAX",
  "0": "2D",
  "1": "3D",
  "2": "IMAX",
};

export const SeatMapCell = {
  Empty: 0,
  Regular: 1,
  VIP: 2,
  SweetBox: 3,
  SweetBoxGap: 4,
} as const;

export type SeatMapCellValue =
  (typeof SeatMapCell)[keyof typeof SeatMapCell];

export type SeatType = "Regular" | "VIP" | "SweetBox" | "Empty";

export interface ScreenDto {
  id: string;
  cinemaId: string;
  code: string;
  rowCount: number;
  columnCount: number;
  totalSeats: number;
  seatMap: string;
  screenType: ScreenType | string;
  isActive: boolean;
  activeSeatCount: number;
  createdAt: string;
}

export interface ScreenSeatDto {
  id: string;
  code: string;
  row: number;
  column: number;
  colSpan: number;
  type: SeatType | string;
  isActive: boolean;
}

export interface ScreenDetailDto {
  id: string;
  cinemaId: string;
  code: string;
  rowCount: number;
  columnCount: number;
  totalSeats: number;
  seatMap: string;
  type: ScreenType | number;
  isActive: boolean;
  createdAt: string;
  seats: ScreenSeatDto[];
}

export interface CreateScreenDto {
  cinemaId: string;
  code: string;
  seatMap: string;
  screenType: ScreenType;
}

export interface UpdateScreenDto {
  code: string;
  screenType: ScreenType;
  seatMap: string;
}

export interface GetScreenRequest {
  cinemaId?: string;
  searchTerm?: string;
  pageNumber?: number;
  pageSize?: number;
}
