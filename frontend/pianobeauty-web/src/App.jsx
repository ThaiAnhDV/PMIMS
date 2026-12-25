import { lazy, Suspense } from 'react';
import { BrowserRouter, Routes, Route, Navigate, Outlet, useSearchParams } from 'react-router-dom';
import Login from './pages/login/login';
import ErrorBoundary from './components/ErrorBoundary';
import GlobalModal from './components/common/GlobalModal';
import { hasSession, getCurrentUser } from './api/authService';

const PersonnelManagement = lazy(() => import('./pages/admin/PersonnelManagement'));
const Dashboard = lazy(() => import('./pages/admin/Dashboard'));
const ForgotPassword = lazy(() => import('./pages/login/ForgotPassword'));
const ResetPassword = lazy(() => import('./pages/login/ResetPassword'));
const VerifyOTP = lazy(() => import('./pages/login/VerifyOTP'));
const WarehouseLocation = lazy(() => import('./pages/admin/WarehouseLocation'));
const InstrumentManagement = lazy(() => import('./pages/admin/InstrumentManagement'));
const MasterData = lazy(() => import('./pages/admin/MasterData'));
const SupplierManagement = lazy(() => import('./pages/admin/SupplierManagement'));
const SupplierBatchManagement = lazy(() => import('./pages/admin/SupplierBatchManagement'));
const PurchaseOrderCreate = lazy(() => import('./pages/admin/SupplierBatchManagement').then((module) => ({ default: module.PurchaseOrderCreate })));
const PurchaseOrderDetail = lazy(() => import('./pages/admin/PurchaseOrderDetail'));
const ReceivingRecordDetail = lazy(() => import('./pages/admin/ReceivingRecordDetail'));
const RepairManagement = lazy(() => import('./pages/admin/RepairManagement'));
const RepairDetail = lazy(() => import('./pages/admin/RepairDetail'));
const RepairOrderCreate = lazy(() => import('./pages/admin/RepairOrderCreate'));
const ReportManagement = lazy(() => import('./pages/admin/ReportManagement'));
const OutboundOrderManagement = lazy(() => import('./pages/admin/OutboundOrderManagement'));
const OutboundOrderCreate = lazy(() => import('./pages/admin/OutboundOrderCreate'));
const OutboundOrderDetail = lazy(() => import('./pages/admin/OutboundOrderDetail'));
const RepairTaskStaff = lazy(() => import('./pages/staff/RepairTaskStaff'));
const ManagerDashboard = lazy(() => import('./pages/manager/ManagerDashboard'));
const ProfileManagement = lazy(() => import('./pages/ProfileManagement'));
const PasswordResetRequests = lazy(() => import('./pages/admin/PasswordResetRequests'));

const InventoryTaskAssignment = lazy(() => import('./pages/manager/InventoryTaskAssignment'));
const InventoryTaskStaff = lazy(() => import('./pages/staff/InventoryTaskStaff'));
const WarehouseTransferTasks = lazy(() => import('./pages/staff/WarehouseTransferTasks'));
const Accounting = lazy(() => import('./pages/business/Accounting'));
const AfterSales = lazy(() => import('./pages/business/AfterSales'));
const ReturnStorage = lazy(() => import('./pages/staff/ReturnStorage'));
const SparePartManagement = lazy(() => import('./pages/admin/SparePartManagement'));
const AccessoryManagement = lazy(() => import('./pages/admin/AccessoryManagement'));
const PermissionManagement = lazy(() => import('./pages/admin/PermissionManagement'));
const PermissionGroupManagement = lazy(() => import('./pages/admin/PermissionGroupManagement'));

function RequireAuth() {
  return hasSession() ? (
    <Outlet />
  ) : (
    <Navigate
      to="/login"
      replace
    />
  );
}

function AfterSalesEntry({ mode }) {
  const [params] = useSearchParams();
  const user = getCurrentUser();
  const role = String(user?.role || user?.roleCode || '')
    .trim()
    .toUpperCase();
  if (['SALE_STAFF', 'SALE'].includes(role)) {
    const orderId = params.get('orderId');
    return (
      <Navigate
        to={`/outbound-orders?tab=dispatch${orderId ? `&orderId=${encodeURIComponent(orderId)}` : ''}`}
        replace
      />
    );
  }
  if (['WAREHOUSE_STAFF', 'STAFF'].includes(role)) {
    const query = params.toString();
    return (
      <Navigate
        to={`/staff/return-storage${query ? `?${query}` : ''}`}
        replace
      />
    );
  }
  return <AfterSales mode={mode} />;
}

function DispatchOrdersRedirect() {
  const [params] = useSearchParams();
  const searchStr = params.toString();
  const orderId = params.get('orderId');
  const target = orderId
    ? `/outbound-orders?tab=dispatch&orderId=${orderId}`
    : searchStr
      ? `/outbound-orders?tab=dispatch&${searchStr}`
      : '/outbound-orders?tab=dispatch';
  return (
    <Navigate
      to={target}
      replace
    />
  );
}

function WarehouseLocationRedirect() {
  const [params] = useSearchParams();
  const searchStr = params.toString();
  const target = searchStr
    ? `/warehouse-management/locations?${searchStr}`
    : '/warehouse-management/locations';
  return (
    <Navigate
      to={target}
      replace
    />
  );
}

function SupplierBatchLegacyRedirect() {
  const [params] = useSearchParams();
  if (params.get('tab') === 'receivings') {
    params.set('tab', 'receiving');
  }
  const query = params.toString();
  return (
    <Navigate
      to={`/supplier-batch-management${query ? `?${query}` : '?tab=contracts'}`}
      replace
    />
  );
}

export default function App() {
  return (
    <BrowserRouter>
      <GlobalModal />
      <Suspense fallback={<div role="status" className="p-6 text-center">Đang tải màn hình...</div>}>
      <Routes>
        <Route
          path="/login"
          element={<Login />}
        />
        <Route
          path="/forgot-password"
          element={<ForgotPassword />}
        />
        <Route
          path="/verify-otp"
          element={<VerifyOTP />}
        />
        <Route
          path="/reset-password"
          element={<ResetPassword />}
        />
        <Route element={<RequireAuth />}>
          <Route
            path="/personnel-management"
            element={<PersonnelManagement />}
          />
          <Route
            path="/user-management"
            element={
              <Navigate
                to="/personnel-management"
                replace
              />
            }
          />
          <Route
            path="/password-reset-requests"
            element={<PasswordResetRequests />}
          />
          <Route
            path="/role-permissions"
            element={<PermissionManagement />}
          />
          <Route
            path="/permission-groups"
            element={<PermissionGroupManagement />}
          />
          <Route
            path="/admin-dashboard"
            element={<Dashboard />}
          />
          <Route
            path="/owner/dashboard"
            element={<Dashboard />}
          />
          <Route
            path="/warehouse-location"
            element={<WarehouseLocationRedirect />}
          />
          <Route
            path="/warehouse-management"
            element={
              <Navigate
                to="/warehouse-management/instruments"
                replace
              />
            }
          />
          <Route
            path="/warehouse-management/instruments"
            element={<InstrumentManagement />}
          />
          <Route
            path="/warehouse-management/accessories"
            element={<AccessoryManagement />}
          />
          <Route
            path="/warehouse-management/parts"
            element={<SparePartManagement />}
          />
          <Route
            path="/warehouse-management/locations"
            element={<WarehouseLocation />}
          />
          <Route
            path="/accessories"
            element={
              <Navigate
                to="/warehouse-management/accessories"
                replace
              />
            }
          />
          <Route
            path="/master-data"
            element={<MasterData />}
          />
          <Route
            path="/supplier-batch-management"
            element={<SupplierBatchManagement />}
          />
          <Route
            path="/admin/supplier-batches"
            element={<SupplierBatchLegacyRedirect />}
          />
          <Route
            path="/supplier-management"
            element={<SupplierManagement />}
          />
          <Route
            path="/suppliers"
            element={<SupplierManagement />}
          />
          <Route
            path="/supplier-batch-management/create"
            element={<PurchaseOrderCreate />}
          />
          <Route
            path="/supplier-batch-management/orders/:batchId"
            element={<PurchaseOrderDetail />}
          />
          <Route
            path="/supplier-batch-management/receiving/:receivingRecordId"
            element={
              <ErrorBoundary>
                <ReceivingRecordDetail />
              </ErrorBoundary>
            }
          />
          <Route
            path="/warehouse-management/instruments/individual"
            element={<InstrumentManagement />}
          />
          <Route
            path="/warehouse-management/parts/catalog"
            element={<SparePartManagement />}
          />
          <Route
            path="/accounting"
            element={<Accounting />}
          />
          <Route
            path="/employee-salaries"
            element={
              <Navigate
                to="/personnel-management"
                replace
              />
            }
          />
          <Route
            path="/customer-returns"
            element={<AfterSalesEntry mode="returns" />}
          />
          <Route
            path="/after-sales"
            element={<AfterSalesEntry mode="service" />}
          />
          <Route
            path="/staff/return-storage"
            element={<ReturnStorage />}
          />
          <Route
            path="/repair-materials"
            element={
              <Navigate
                to="/repair"
                replace
              />
            }
          />
          <Route
            path="/instrument-assessments"
            element={
              <Navigate
                to="/repair"
                replace
              />
            }
          />
          <Route
            path="/repair"
            element={<RepairManagement />}
          />
          <Route
            path="/repair/create"
            element={<RepairOrderCreate />}
          />
          <Route
            path="/repair/:repairOrderId"
            element={<RepairDetail />}
          />
          <Route
            path="/report"
            element={<ReportManagement />}
          />
          <Route
            path="/outbound-orders"
            element={<OutboundOrderManagement />}
          />
          <Route
            path="/dispatch-orders"
            element={<DispatchOrdersRedirect />}
          />
          <Route
            path="/outbound-orders/create"
            element={<OutboundOrderCreate />}
          />
          <Route
            path="/outbound-orders/:orderId"
            element={<OutboundOrderDetail />}
          />
          <Route
            path="/manager-dashboard"
            element={<ManagerDashboard />}
          />
          <Route
            path="/inventory-audit"
            element={
              <Navigate
                to="/manager/inventory-task-assignment"
                replace
              />
            }
          />
          <Route
            path="/inventory-audit/assignment"
            element={<InventoryTaskAssignment />}
          />
          <Route
            path="/inventory-audit/stocktake"
            element={<InventoryTaskStaff />}
          />
          <Route
            path="/manager/inventory-task-assignment"
            element={<InventoryTaskAssignment />}
          />
          <Route
            path="/staff/inventory-stocktake"
            element={<InventoryTaskStaff />}
          />
          <Route
            path="/staff/repair-tasks"
            element={<RepairTaskStaff />}
          />
          <Route
            path="/staff/transfer-tasks"
            element={<WarehouseTransferTasks />}
          />
          <Route
            path="/dashboard"
            element={<InventoryTaskStaff />}
          />
          <Route
            path="/profile-management"
            element={<ProfileManagement />}
          />
        </Route>
        <Route
          path="/"
          element={
            <Navigate
              to="/login"
              replace
            />
          }
        />
      </Routes>
      </Suspense>
    </BrowserRouter>
  );
}
