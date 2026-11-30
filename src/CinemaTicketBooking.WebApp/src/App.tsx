import { lazy, Suspense, useEffect, type ReactNode } from "react";
import { BrowserRouter, Navigate, Outlet, Route, Routes } from "react-router-dom";
import { useAuthStore } from "./shared/stores/auth-store";
import LoadingOverlay from "./shared/components/LoadingOverlay";
import {
  AdminPermissions,
  hasPermission,
} from "./shared/auth/permissions";

const Footer = lazy(() => import("./customer/components/Footer"));
const Header = lazy(() => import("./customer/components/Header"));
const Checkout = lazy(() => import("./customer/pages/Checkout"));
const MovieList = lazy(() => import("./customer/pages/MovieList"));
const MovieWithShowTimes = lazy(
  () => import("./customer/pages/MovieWithShowtimes"),
);
const ShowtimeSeatSelection = lazy(
  () => import("./customer/pages/ShowtimeSeatSelection"),
);
const PaymentResult = lazy(() => import("./customer/pages/PaymentResult"));
const MockPayment = lazy(() => import("./customer/pages/MockPayment"));
const RetryPayment = lazy(() => import("./customer/pages/RetryPayment"));
const Showtimes = lazy(() => import("./customer/pages/Showtimes"));
const Profile = lazy(() => import("./customer/pages/Profile"));
const MovieManagement = lazy(() => import("./admin/pages/MovieManagement"));
const CinemaManagement = lazy(() => import("./admin/pages/CinemaManagement"));
const ScreenManagement = lazy(() => import("./admin/pages/ScreenManagement"));
const ShowtimeManagement = lazy(
  () => import("./admin/pages/ShowtimeManagement"),
);
const PricingManagement = lazy(() => import("./admin/pages/PricingManagement"));
const ConcessionManagement = lazy(
  () => import("./admin/pages/ConcessionManagement"),
);
const DashboardManagement = lazy(
  () => import("./admin/pages/DashboardManagement"),
);
const UserManagement = lazy(() => import("./admin/pages/UserManagement"));
const RoleManagement = lazy(() => import("./admin/pages/RoleManagement"));
const BookingManagement = lazy(
  () => import("./admin/pages/BookingManagement"),
);

function ClientLayout() {
  return (
    <div className="min-h-screen bg-background text-on-background font-body selection:bg-secondary/30">
      <Header />
      <Outlet />
      <Footer />
    </div>
  );
}

const adminLandingRoutes = [
  { path: "/admin/dashboard", permission: AdminPermissions.dashboard },
  { path: "/admin/bookings", permission: AdminPermissions.bookings },
  { path: "/admin/movies", permission: AdminPermissions.movies },
  { path: "/admin/cinemas", permission: AdminPermissions.cinemas },
  { path: "/admin/screens", permission: AdminPermissions.screens },
  { path: "/admin/showtimes", permission: AdminPermissions.showtimes },
  { path: "/admin/pricing", permission: AdminPermissions.pricing },
  { path: "/admin/concessions", permission: AdminPermissions.concessions },
  { path: "/admin/users", permission: AdminPermissions.users },
  { path: "/admin/roles", permission: AdminPermissions.roles },
] as const;

function RequirePermission({
  permission,
  children,
}: {
  permission: string;
  children: ReactNode;
}) {
  const permissions = useAuthStore((state) => state.user?.permissions);

  return hasPermission(permissions, permission) ? (
    children
  ) : (
    <Navigate to="/movies" replace />
  );
}

function AdminIndex() {
  const permissions = useAuthStore((state) => state.user?.permissions);
  const landingRoute = adminLandingRoutes.find((route) =>
    hasPermission(permissions, route.permission),
  );

  return <Navigate to={landingRoute?.path ?? "/movies"} replace />;
}

function App() {
  const initialize = useAuthStore((s) => s.initialize);
  const isInitialized = useAuthStore((s) => s.isInitialized);

  useEffect(() => {
    initialize();
  }, [initialize]);

  if (!isInitialized) {
    return <LoadingOverlay />;
  }

  return (
    <BrowserRouter>
      <Suspense fallback={<LoadingOverlay />}>
        <Routes>
          {/* Client routes */}
          <Route element={<ClientLayout />}>
            <Route path="/movies" element={<MovieList />} />
            <Route
              path="/movies/:movieId/showtimes"
              element={<MovieWithShowTimes />}
            />
            <Route path="/showtimes" element={<Showtimes />} />
            <Route
              path="/showtimes/:showtimeId/seats"
              element={<ShowtimeSeatSelection />}
            />
            <Route path="/checkout" element={<Checkout />} />
            <Route path="/payment-result" element={<PaymentResult />} />
            <Route
              path="/mock-payment"
              element={
                import.meta.env.DEV ? (
                  <MockPayment />
                ) : (
                  <Navigate to="/movies" replace />
                )
              }
            />
            <Route path="/retry-payment" element={<RetryPayment />} />
            <Route
              path="/booking-history"
              element={<Navigate to="/profile" replace />}
            />
            <Route path="/profile" element={<Profile />} />
          </Route>

          {/* Admin routes */}
          <Route path="/admin" element={<AdminIndex />} />
          <Route
            path="/admin/dashboard"
            element={
              <RequirePermission permission={AdminPermissions.dashboard}>
                <DashboardManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/bookings"
            element={
              <RequirePermission permission={AdminPermissions.bookings}>
                <BookingManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/movies"
            element={
              <RequirePermission permission={AdminPermissions.movies}>
                <MovieManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/cinemas"
            element={
              <RequirePermission permission={AdminPermissions.cinemas}>
                <CinemaManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/screens"
            element={
              <RequirePermission permission={AdminPermissions.screens}>
                <ScreenManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/showtimes"
            element={
              <RequirePermission permission={AdminPermissions.showtimes}>
                <ShowtimeManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/pricing"
            element={
              <RequirePermission permission={AdminPermissions.pricing}>
                <PricingManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/concessions"
            element={
              <RequirePermission permission={AdminPermissions.concessions}>
                <ConcessionManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/users"
            element={
              <RequirePermission permission={AdminPermissions.users}>
                <UserManagement />
              </RequirePermission>
            }
          />
          <Route
            path="/admin/roles"
            element={
              <RequirePermission permission={AdminPermissions.roles}>
                <RoleManagement />
              </RequirePermission>
            }
          />

          {/* Catch-all route */}
          <Route path="*" element={<Navigate to="/movies" replace />} />
        </Routes>
      </Suspense>
    </BrowserRouter>
  );
}

export default App;
