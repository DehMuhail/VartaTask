import { Routes, Route } from "react-router-dom";
import Header from "../shared/ui/header";
import Sidebar from "../shared/ui/sidebar";
import { usePageTitle } from "./usePageTitle";
import EmployeesPage from "../pages/EmployeesPage";
import DepartmentsPage from "../pages/DepartmentsPage";
import RoomsPage from "../pages/RoomsPage.tsx";
import AccessRulesPage from "../pages/AccessRulesPage";
import AccessEventsPage from "../pages/AccessEventsPage";
import AnalyticsPage from "../pages/AnalyticsPage";

export default function AppShell() {
  usePageTitle("Varta");

  return (
    <div className="min-h-screen flex flex-col">
      <Header />
      <div className="flex flex-1">
        <Sidebar />
        <main className="flex-1 p-4 lg:p-6 bg-base-200">
          <Routes>
            <Route path="/" element={<EmployeesPage />} />
            <Route path="/employees" element={<EmployeesPage />} />
            <Route path="/departments" element={<DepartmentsPage />} />
            <Route path="/rooms" element={<RoomsPage />} />
            <Route path="/access" element={<AccessRulesPage />} />
            <Route path="/events" element={<AccessEventsPage />} />
            <Route path="/analytics" element={<AnalyticsPage />} />
          </Routes>
        </main>
      </div>
    </div>
  );
}
