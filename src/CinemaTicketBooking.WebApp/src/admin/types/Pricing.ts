export type ScreenType =
  | "TwoD"
  | "ThreeD"
  | "IMAX";

export type SeatType = "Regular" | "VIP" | "Sweetbox";

export interface PricingPolicyDto {
  id: string;
  cinemaId: string;
  cinemaName?: string;
  basePrice: number;
  screenType: ScreenType | string;
  seatType: SeatType | string;
  screenCoefficient: number;
  seatCoefficient: number;
  weekendCoefficient: number;
  weekDayPrice: number;
  weekendPrice: number;
  createdAt?: string;
}

export interface GetPricingPoliciesRequest {
  pageNumber?: number;
  pageSize?: number;
  cinemaId?: string;
  screenType?: string;
  seatType?: string;
}

export interface ConfigurePricingPolicyDto {
  cinemaId: string;
  basePrice: number;
  weekendCoefficient: number;
  screenCoefficients: Record<string, number>;
  seatCoefficients: Record<string, number>;
}

export function normalizeScreenType(
  type: ScreenType | (string & {}),
): {
  label: string;
  className: string;
} {
  switch (type) {
    case "TwoD":
    case "2D":
      return {
        label: "2D",
        className: "bg-white/5 text-slate-200 border-white/10",
      };

    case "ThreeD":
    case "3D":
      return {
        label: "3D",
        className: "bg-cyan-500/10 text-cyan-300 border-cyan-400/30",
      };

    case "IMAX":
      return {
        label: "IMAX",
        className: "bg-primary/10 text-primary border-primary/30",
      };

    default:
      return {
        label: type || "Không xác định",
        className:
          "bg-surface-container-high text-on-surface border-outline-variant/30",
      };
  }
}

export function normalizeSeatType(
  type: SeatType | (string & {}),
): {
  label: string;
  className: string;
} {
  switch (type) {
    case "Regular":
      return {
        label: type,
        className: "bg-surface-container text-slate-300 border-white/10",
      };

    case "VIP":
      return {
        label: type,
        className: "bg-amber-500/10 text-amber-300 border-amber-300/30",
      };

    case "Sweetbox":
    case "SweetBox":
      return {
        label: "Sweetbox",
        className: "bg-fuchsia-500/10 text-fuchsia-300 border-fuchsia-300/30",
      };

    default:
      return {
        label: type || "Không xác định",
        className:
          "bg-surface-container-high text-on-surface border-outline-variant/30",
      };
  }
}
