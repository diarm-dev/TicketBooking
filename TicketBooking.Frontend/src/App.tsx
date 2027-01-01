import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useState } from 'react';
import { Route, Routes } from 'react-router';
import { ApiError } from './api/client';
import { Layout } from './components/layout/Layout';
import { I18nProvider } from './i18n/I18nProvider';
import { BookingTicketsPage } from './pages/BookingTicketsPage';
import { BookingsPage } from './pages/BookingsPage';
import { CheckoutPage } from './pages/CheckoutPage';
import { CreditsPage } from './pages/CreditsPage';
import { EventDetailsPage } from './pages/EventDetailsPage';
import { EventsPage } from './pages/EventsPage';
import { HomePage } from './pages/HomePage';
import { ManagementPage } from './pages/ManagementPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { PaymentPage } from './pages/PaymentPage';
import { RegisterPage } from './pages/RegisterPage';
import { SeatSelectionPage } from './pages/SeatSelectionPage';
import { TicketsPage } from './pages/TicketsPage';

const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 5_000,
        // Only reads are retried, and only when the server did not answer.
        retry: (failures, error) => failures < 1 && error instanceof ApiError && error.status === 0,
        retryDelay: 800,
      },
      mutations: { retry: false },
    },
  });

export function App() {
  const [queryClient] = useState(createQueryClient);
  return (
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <Routes>
          <Route element={<Layout />}>
            <Route index element={<HomePage />} />
            <Route path="events" element={<EventsPage />} />
            <Route path="events/:id" element={<EventDetailsPage />} />
            <Route path="events/:id/seats" element={<SeatSelectionPage />} />
            <Route path="checkout/:eventId" element={<CheckoutPage />} />
            <Route path="bookings" element={<BookingsPage />} />
            <Route path="bookings/:id/pay" element={<PaymentPage />} />
            <Route path="bookings/:id/tickets" element={<BookingTicketsPage />} />
            <Route path="tickets" element={<TicketsPage />} />
            <Route path="register" element={<RegisterPage />} />
            <Route path="management" element={<ManagementPage />} />
            <Route path="credits" element={<CreditsPage />} />
            <Route path="*" element={<NotFoundPage />} />
          </Route>
        </Routes>
      </I18nProvider>
    </QueryClientProvider>
  );
}
