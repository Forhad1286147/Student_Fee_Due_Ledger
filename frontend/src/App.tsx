import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { ErrorBoundary } from './components/ErrorBoundary';
import { Layout } from './components/Layout';
import { BranchProvider } from './context/BranchContext';
import { CollectionsPage } from './pages/CollectionsPage';
import { DueReportPage } from './pages/DueReportPage';
import { EnrollPage } from './pages/EnrollPage';
import { SetupPage } from './pages/SetupPage';
import { StudentDetailsPage } from './pages/StudentDetailsPage';
import { StudentsPage } from './pages/StudentsPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

export function App() {
  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <BranchProvider>
          <BrowserRouter>
            <Routes>
              <Route element={<Layout />}>
                <Route path="/" element={<Navigate to="/students" replace />} />
                <Route path="/students" element={<StudentsPage />} />
                <Route path="/students/:studentId" element={<StudentDetailsPage />} />
                <Route path="/enroll" element={<EnrollPage />} />
                <Route path="/collections" element={<CollectionsPage />} />
                <Route path="/due-report" element={<DueReportPage />} />
                <Route path="/setup" element={<SetupPage />} />
                <Route path="*" element={<Navigate to="/students" replace />} />
              </Route>
            </Routes>
          </BrowserRouter>
        </BranchProvider>
      </QueryClientProvider>
    </ErrorBoundary>
  );
}

export default App;
