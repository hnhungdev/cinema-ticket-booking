import {
  HubConnection,
  HubConnectionBuilder,
  LogLevel,
} from "@microsoft/signalr";
import { type SeatStatusChangedRealtimeEvent } from "../types/ShowTime";

const SHOWTIME_SEAT_STATUS_CHANGED_EVENT = "showtime-seat-status-changed";

function extractSeatCodeFromTicketCode(ticketCode: string): string {
  if (!ticketCode) {
    return ticketCode;
  }

  const segments = ticketCode.split("-");
  if (segments.length >= 3) {
    return segments[segments.length - 1];
  }

  return ticketCode;
}

function resolveHubUrl() {
  const configuredBase = import.meta.env.VITE_API_BASE_URL;
  const fallbackBase =
    typeof window !== "undefined"
      ? window.location.origin
      : "http://localhost:5000";

  try {
    return new URL("/hubs/tickets", configuredBase || fallbackBase).toString();
  } catch {
    return `${fallbackBase}/hubs/tickets`;
  }
}

export async function connectTicketStatusHub(
  showtimeId: string,
  onStatusChanged: (event: SeatStatusChangedRealtimeEvent) => void,
): Promise<HubConnection> {
  const connection = new HubConnectionBuilder()
    .withUrl(resolveHubUrl(), {
      withCredentials: false,
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();

  connection.on(
    SHOWTIME_SEAT_STATUS_CHANGED_EVENT,
    (payload: SeatStatusChangedRealtimeEvent) => {
      onStatusChanged({
        ...payload,
        seatCode: extractSeatCodeFromTicketCode(payload.seatCode),
        lockedBy: payload.lockedBy ?? null,
        bookingId: payload.bookingId ?? null,
      });
    },
  );

  await connection.start();
  await connection.invoke("SubscribeShowTime", showtimeId);

  return connection;
}
