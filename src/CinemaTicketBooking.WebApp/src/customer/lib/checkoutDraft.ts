const PREFIX = "cinemaTicketBooking.checkoutDraft";

export type CheckoutDraft = {
  selectedSeatIds: string[];
};

export function saveCheckoutDraft(showtimeId: string, data: CheckoutDraft) {
  try {
    window.sessionStorage.setItem(
      `${PREFIX}.${showtimeId}`,
      JSON.stringify({ ...data, at: Date.now() }),
    );
  } catch {
    // ignore
  }
}

export function loadCheckoutDraft(showtimeId: string): CheckoutDraft | null {
  try {
    const raw = window.sessionStorage.getItem(`${PREFIX}.${showtimeId}`);
    if (!raw) {
      return null;
    }
    const p = JSON.parse(raw) as { selectedSeatIds?: string[] };
    if (!p.selectedSeatIds || p.selectedSeatIds.length === 0) {
      return null;
    }
    return { selectedSeatIds: p.selectedSeatIds };
  } catch {
    return null;
  }
}

export function clearCheckoutDraft(showtimeId: string) {
  try {
    window.sessionStorage.removeItem(`${PREFIX}.${showtimeId}`);
  } catch {
    // ignore
  }
}
