export type AdminBookingStatus =
  | "Pending"
  | "Confirmed"
  | "CheckedIn"
  | "Cancelled"
  | "Expired";

export interface BookingSeatItem {
  seatCode: string;
  price: number;
}

export interface BookingConcessionItem {
  name: string;
  quantity: number;
  amount: number;
}

export interface AdminBookingItemDto {
  bookingId: string;
  bookingCode: string;
  checkInCode: string;
  customerName: string;
  customerEmail: string;
  customerPhoneNumber: string;
  movieName: string;
  movieThumbnailUrl: string;
  cinemaId: string;
  cinemaName: string;
  screenCode: string;
  screenType: string;
  showTimeDate: string;
  showTimeStartAt: string;
  seats: BookingSeatItem[];
  concessions: BookingConcessionItem[];
  totalAmount: number;
  status: AdminBookingStatus;
  createdAt: string;
  checkedInAt?: string | null;
}

export interface GetAdminBookingsRequest {
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
  status?: string;
  cinemaId?: string;
  date?: string;
}
